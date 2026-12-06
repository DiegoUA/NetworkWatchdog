using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Extensions.Logging.Abstractions;
using NetworkWatchdogService;
using NetworkWatchdogService.Models;

namespace NetworkWatchdog.Tests;

public class WorkerProtectionAndValidationTests
{
    [Theory]
    [InlineData(0, "Idle")]
    [InlineData(4, "System")]
    public void TerminationProtection_RefusesKernelPids(int pid, string name)
    {
        bool refused = Worker.TryGetTerminationRefusalReason(pid, name, selfPid: 9999, hostedServiceCount: 0, isRelatedProcess: false, out string reason);

        Assert.True(refused);
        Assert.Contains("<= 4", reason);
    }

    [Fact]
    public void TerminationProtection_RefusesSelfPid()
    {
        bool refused = Worker.TryGetTerminationRefusalReason(4321, "custom.exe", selfPid: 4321, hostedServiceCount: 1, isRelatedProcess: false, out string reason);

        Assert.True(refused);
        Assert.Contains("own process", reason);
    }

    [Theory]
    [InlineData("lsass")]
    [InlineData("LSASS.EXE")]
    [InlineData("csrss")]
    [InlineData("wininit")]
    [InlineData("services")]
    [InlineData("NetworkWatchdogService")]
    public void TerminationProtection_RefusesCriticalProcesses(string processName)
    {
        bool refused = Worker.TryGetTerminationRefusalReason(1200, processName, selfPid: 9999, hostedServiceCount: 1, isRelatedProcess: false, out string reason);

        Assert.True(refused);
        Assert.Contains("protected critical-process list", reason);
    }

    [Fact]
    public void TerminationProtection_RefusesSharedSvchost_AndRelatedSvchost()
    {
        bool sharedRefused = Worker.TryGetTerminationRefusalReason(1500, "svchost", selfPid: 9999, hostedServiceCount: 3, isRelatedProcess: false, out string sharedReason);
        bool unverifiedRefused = Worker.TryGetTerminationRefusalReason(1500, "svchost", selfPid: 9999, hostedServiceCount: -1, isRelatedProcess: false, out _);
        bool relatedRefused = Worker.TryGetTerminationRefusalReason(1500, "svchost", selfPid: 9999, hostedServiceCount: 1, isRelatedProcess: true, out string relatedReason);
        bool singleServiceAllowed = Worker.TryGetTerminationRefusalReason(1500, "svchost", selfPid: 9999, hostedServiceCount: 1, isRelatedProcess: false, out _);

        Assert.True(sharedRefused);
        Assert.Contains("3 services", sharedReason);
        Assert.True(unverifiedRefused);
        Assert.True(relatedRefused);
        Assert.Contains("related process", relatedReason);
        Assert.False(singleServiceAllowed);
    }

    [Fact]
    public void TerminationProtection_AllowsNormalTestProcess()
    {
        bool refused = Worker.TryGetTerminationRefusalReason(12345, "NwLeakTestService", selfPid: 9999, hostedServiceCount: 1, isRelatedProcess: false, out string reason);

        Assert.False(refused);
        Assert.Equal(string.Empty, reason);
    }

    [Fact]
    public void StartTimeVerification_DetectsPidReuse()
    {
        var originalUtc = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);
        var reusedUtc = originalUtc.AddSeconds(5);

        Assert.True(Worker.IsSameProcessStartTime(originalUtc.ToLocalTime(), originalUtc));
        Assert.False(Worker.IsSameProcessStartTime(reusedUtc.ToLocalTime(), originalUtc));
    }

    [Theory]
    [InlineData(199, false)]
    [InlineData(200, true)]
    [InlineData(1000, true)]
    [InlineData(10000, true)]
    [InlineData(10001, false)]
    public void ConfigValidation_EnforcesThresholdRange(int threshold, bool expectedValid)
    {
        var cmd = new ConfigUpdateCommand { NewGlobalThreshold = threshold };
        bool valid = Worker.ValidateConfigUpdateCommand(cmd, out string error);

        Assert.Equal(expectedValid, valid);
        if (!expectedValid) Assert.Contains("200", error);
    }

    [Theory]
    [InlineData("..\\evil", false)]
    [InlineData("C:\\temp\\app.exe", false)]
    [InlineData(".", false)]
    [InlineData("NwLeakTestService.exe", true)]
    public void ConfigValidation_ValidatesWhitelistEntries(string raw, bool expectedValid)
    {
        var cmd = new ConfigUpdateCommand { AddWhitelist = raw };
        bool valid = Worker.ValidateConfigUpdateCommand(cmd, out _);

        Assert.Equal(expectedValid, valid);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("evidence.zip", false)]
    [InlineData("..\\..\\evidence.zip", false)]
    [InlineData("C:\\temp\\..\\evidence.zip", false)]
    [InlineData("\\\\server\\share\\evidence.zip", false)]
    [InlineData("\\\\?\\C:\\temp\\evidence.zip", false)]
    [InlineData("C:\\temp\\evidence.txt", false)]
    [InlineData("C:\\temp\\evidence.zip\n", false)]
    [InlineData("C:\\temp\\evidence.zip", true)]
    public void ExportPathValidation_BlocksTraversalUncAndNonZip(string? path, bool expectedValid)
    {
        bool valid = Worker.ValidateExportDestinationPath(path, out _, out _);

        Assert.Equal(expectedValid, valid);
    }

    [Theory]
    [InlineData(WellKnownSidType.AuthenticatedUserSid)]
    [InlineData(WellKnownSidType.BuiltinAdministratorsSid)]
    public void BuildPipeSecurity_DeniesNetworkSidFirst_AndAllowsExactSids(WellKnownSidType expectedCallerSid)
    {
        var serviceSid = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
        var sec = Worker.BuildPipeSecurity(expectedCallerSid, serviceSid);

        Assert.True(sec.AreAccessRulesProtected);
        var rules = sec.GetAccessRules(includeExplicit: true, includeInherited: false, typeof(SecurityIdentifier))
            .Cast<PipeAccessRule>()
            .ToList();

        Assert.Equal(3, rules.Count);

        var networkSid = new SecurityIdentifier(WellKnownSidType.NetworkSid, null);
        Assert.Equal(AccessControlType.Deny, rules[0].AccessControlType);
        Assert.Equal(networkSid, rules[0].IdentityReference);

        var callerSid = new SecurityIdentifier(expectedCallerSid, null);
        var allowRules = rules.Skip(1).ToList();
        Assert.All(allowRules, r => Assert.Equal(AccessControlType.Allow, r.AccessControlType));
        Assert.Equal(
            new HashSet<SecurityIdentifier> { callerSid, serviceSid },
            allowRules.Select(r => (SecurityIdentifier)r.IdentityReference).ToHashSet());

        var callerRule = allowRules.Single(r => r.IdentityReference.Equals(callerSid));
        Assert.True(callerRule.PipeAccessRights.HasFlag(PipeAccessRights.ReadWrite));

        var serviceRule = allowRules.Single(r => r.IdentityReference.Equals(serviceSid));
        Assert.True(serviceRule.PipeAccessRights.HasFlag(PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance));
    }

    [Fact]
    public void TryCreateFirstPipeInstance_FailsClosedWhenPipeNameAlreadyHeld()
    {
        string pipeName = "NetworkWatchdog_Test_" + Guid.NewGuid().ToString("N");
        var sec = Worker.BuildPipeSecurity(WellKnownSidType.BuiltinAdministratorsSid, serviceSid: null);

        using var squatter = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1);
        var second = Worker.TryCreateFirstPipeInstance(pipeName, sec, NullLogger.Instance);

        Assert.Null(second);
    }
}
