using System.Diagnostics;
using System.IO.Compression;

namespace TreadmillRunner.IntegrationTests;

public sealed class ReleaseScriptContractTests
{
  private static readonly string ProjectRoot = FindProjectRoot();

  [Theory]
  [InlineData("initialize-release-signer.ps1")]
  [InlineData("install-stable-update-feed.ps1")]
  [InlineData("package-update.ps1")]
  [InlineData("create-update-acceptance-feed.ps1")]
  [InlineData("select-update-acceptance-fixture.ps1")]
  [InlineData("install-gateway-service.ps1")]
  [InlineData("accept-gateway-service.ps1")]
  [InlineData("publish-release.ps1")]
  [InlineData("Install-TreadmillRunner.ps1")]
  [InlineData("new-installer-bundle.ps1")]
  [InlineData("create-github-release.ps1")]
  [InlineData("test.ps1")]
  [InlineData("playwright.ps1")]
  [InlineData("inspect-service-recovery.ps1")]
  [InlineData("validate-connectiq.ps1")]
  [InlineData("verify-change.ps1")]
  [InlineData("physical-acceptance-preflight.ps1")]
  [InlineData("verify-recovery-acceptance.ps1")]
  [InlineData("run-deployment.ps1")]
  [InlineData("new-operator-access-secret.ps1")]
  [InlineData("capture-bluetooth-etw.ps1")]
  public async Task Release_script_has_valid_PowerShell_syntax(string scriptName)
  {
    string scriptPath = Path.Combine(ProjectRoot, "eng", scriptName);
    var startInfo = new ProcessStartInfo
    {
      FileName = "powershell.exe",
      UseShellExecute = false,
      CreateNoWindow = true,
      RedirectStandardError = true,
      RedirectStandardOutput = true,
    };
    startInfo.ArgumentList.Add("-NoProfile");
    startInfo.ArgumentList.Add("-NonInteractive");
    startInfo.ArgumentList.Add("-Command");
    string escapedPath = scriptPath.Replace("'", "''", StringComparison.Ordinal);
    startInfo.ArgumentList.Add(
      $"$tokens = $null; $errors = $null; [System.Management.Automation.Language.Parser]::ParseFile('{escapedPath}', [ref]$tokens, [ref]$errors) | Out-Null; if ($errors.Count -gt 0) {{ $errors | ForEach-Object {{ [Console]::Error.WriteLine($_) }}; exit 1 }}");
    using Process process = Process.Start(startInfo)!;
    string error = await process.StandardError.ReadToEndAsync();
    await process.WaitForExitAsync();

    Assert.True(process.ExitCode == 0, $"{scriptName} has invalid PowerShell syntax: {error}");
  }

  [Fact]
  public void Bluetooth_etw_capture_uses_the_supported_multi_provider_file_contract()
  {
    string script = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "capture-bluetooth-etw.ps1"));

    Assert.Contains("'-pf', $providerFile", script, StringComparison.Ordinal);
    Assert.Contains("Set-Content -LiteralPath $providerFile -Encoding Ascii", script, StringComparison.Ordinal);
    Assert.Contains("Remove-Item -LiteralPath $providerFile", script, StringComparison.Ordinal);
    Assert.DoesNotContain("$arguments += @('-p'", script, StringComparison.Ordinal);
  }

  [Fact]
  public void GitHub_release_and_offline_install_scripts_preserve_the_local_signer_and_signed_bundle_contract()
  {
    string release = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "create-github-release.ps1"));
    string package = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "package-update.ps1"));
    string installer = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "Install-TreadmillRunner.ps1"));
    string installerBundle = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "new-installer-bundle.ps1"));
    string test = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "test.ps1"));
    string build = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "build.ps1"));

    Assert.Contains("belgian-coder/treadmill-runner", release, StringComparison.Ordinal);
    Assert.Contains("gh auth status", release, StringComparison.Ordinal);
    Assert.Contains("stable.manifest.json", release, StringComparison.Ordinal);
    Assert.Contains("offline-update.zip", release, StringComparison.Ordinal);
    Assert.Contains("--draft", release, StringComparison.Ordinal);
    Assert.Contains("--verify-tag", release, StringComparison.Ordinal);
    Assert.Contains("git tag -a $tag", release, StringComparison.Ordinal);
    Assert.Contains("git fetch origin \"refs/tags/${tag}:refs/tags/${tag}\"", release, StringComparison.Ordinal);
    Assert.Contains("git rev-list -n 1", release, StringComparison.Ordinal);
    Assert.Contains("git cat-file -t", release, StringComparison.Ordinal);
    Assert.Contains("not an annotated tag", release, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("Tags are never moved", release, StringComparison.Ordinal);
    Assert.Contains("must be newer than every published release", release, StringComparison.Ordinal);
    Assert.Contains("Assert-OriginRepository", release, StringComparison.Ordinal);
    Assert.Contains("git remote get-url --push origin", release, StringComparison.Ordinal);
    Assert.Contains("Get-GhReleaseView", release, StringComparison.Ordinal);
    Assert.Contains("Could not inspect GitHub release", release, StringComparison.Ordinal);
    Assert.Contains("not found", release, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("[switch] $Validate", release, StringComparison.Ordinal);
    Assert.Contains("TREADMILLRUNNER_UPDATE_SHOWCASE = '0'", release, StringComparison.Ordinal);
    Assert.Contains("full-acceptance.json", release, StringComparison.Ordinal);
    Assert.Contains("sourceRevision -eq $head", release, StringComparison.Ordinal);
    Assert.Contains("FromHours(8)", release, StringComparison.Ordinal);
    Assert.Contains("browserAcceptanceRequired", release, StringComparison.Ordinal);
    Assert.Contains("src/TreadmillRunner\\.Gateway/wwwroot/", release, StringComparison.Ordinal);
    Assert.Contains("acceptanceLevel", release, StringComparison.Ordinal);
    Assert.Contains("browserScope", release, StringComparison.Ordinal);
    Assert.Contains("schemaVersion -eq 3", release, StringComparison.Ordinal);
    Assert.Contains("-NoBrowser:(-not $browserAcceptanceRequired)", release, StringComparison.Ordinal);
    Assert.Contains("verify-change.ps1') -Configuration Release -Release", release, StringComparison.Ordinal);
    Assert.Contains("BudgetMinutes = 10", release, StringComparison.Ordinal);
    Assert.Contains("Assert-ReleaseBudget -Stage 'tag creation'", release, StringComparison.Ordinal);
    Assert.Contains("the verified draft remains resumable", release, StringComparison.Ordinal);
    Assert.DoesNotContain("playwright.ps1') -Configuration Release -TimeoutMinutes 7", release, StringComparison.Ordinal);
    Assert.Contains("Release validation changed tracked or untracked files", release, StringComparison.Ordinal);
    Assert.Contains("origin/main changed during release validation", release, StringComparison.Ordinal);
    Assert.Contains("validated source changed while release assets were being prepared", release, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("ReleaseNotes must exactly match the existing draft release", release, StringComparison.Ordinal);
    Assert.Contains("build-metadata.json", release, StringComparison.Ordinal);
    Assert.Contains("sourceRevision -ne $Head", release, StringComparison.Ordinal);
    Assert.Contains("ExpectedBuildId", release, StringComparison.Ordinal);
    Assert.Contains("stable manifest does not match", release, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("VerifyData", release, StringComparison.Ordinal);
    Assert.Contains("offline update bundle must contain exactly", release, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("installer bundle build provenance", release, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("staged output was discarded", release, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("OutputRoot $stagingRoot", release, StringComparison.Ordinal);
    Assert.DoesNotContain("SHA256]::HashData", release, StringComparison.Ordinal);
    Assert.DoesNotContain("Convert]::ToHexString", release, StringComparison.Ordinal);
    Assert.Contains("draft release contains unexpected assets", release, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("gh release upload $tag @assets", release, StringComparison.Ordinal);
    Assert.Contains("--clobber", release, StringComparison.Ordinal);
    Assert.Contains("existing draft", release, StringComparison.OrdinalIgnoreCase);
    Assert.DoesNotContain("GitHubToken", release, StringComparison.OrdinalIgnoreCase);
    Assert.DoesNotContain("ConvertTo-SecureString", release, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("offline-update.zip", package, StringComparison.Ordinal);
    Assert.Contains("NoCompression", package, StringComparison.Ordinal);
    Assert.Contains("#Requires -RunAsAdministrator", installer, StringComparison.Ordinal);
    Assert.Contains("Microsoft\\.AspNetCore\\.App 11", installer, StringComparison.Ordinal);
    Assert.Contains("NetworkCategory -eq 'Private'", installer, StringComparison.Ordinal);
    Assert.Contains("TreadmillRunner setup", installer, StringComparison.Ordinal);
    Assert.Contains("INSTALL.txt", installerBundle, StringComparison.Ordinal);
    Assert.Contains("docs/installation.md", installerBundle, StringComparison.Ordinal);
    Assert.Contains("-p:WasmBuildNative=false", test, StringComparison.Ordinal);
    Assert.Contains("-p:InvariantGlobalization=false", test, StringComparison.Ordinal);
    Assert.Contains("SkipNativeWeb", build, StringComparison.Ordinal);
    Assert.Contains("-p:WasmBuildNative=false", build, StringComparison.Ordinal);
    Assert.Contains("-p:InvariantGlobalization=false", build, StringComparison.Ordinal);
  }

  [Fact]
  public void GitHub_Actions_is_completely_disabled_and_release_builds_stay_local()
  {
    string workflows = Path.Combine(ProjectRoot, ".github", "workflows");
    string dependabot = Path.Combine(ProjectRoot, ".github", "dependabot.yml");
    string release = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "create-github-release.ps1"));

    Assert.False(Directory.Exists(workflows) && Directory.EnumerateFiles(workflows, "*", SearchOption.AllDirectories).Any());
    Assert.False(File.Exists(dependabot));
    Assert.Contains("publish-release.ps1", release, StringComparison.Ordinal);
    Assert.Contains("gh release create", release, StringComparison.Ordinal);
  }

  [Fact]
  public void Local_publish_embeds_a_content_fingerprint_and_records_release_provenance()
  {
    string script = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "publish-release.ps1"));
    string buildProps = File.ReadAllText(Path.Combine(ProjectRoot, "Directory.Build.props"));
    string webProject = File.ReadAllText(Path.Combine(ProjectRoot, "src", "TreadmillRunner.Web", "TreadmillRunner.Web.csproj"));
    string gatewayProject = File.ReadAllText(Path.Combine(ProjectRoot, "src", "TreadmillRunner.Gateway", "TreadmillRunner.Gateway.csproj"));

    Assert.Contains("git -C $projectRoot diff --binary HEAD -- src Directory.Build.props", script, StringComparison.Ordinal);
    Assert.Contains("$sourceDiff = @(& git -C $projectRoot diff --binary HEAD -- src Directory.Build.props)", script, StringComparison.Ordinal);
    Assert.Contains("The reviewed source diff could not be determined.", script, StringComparison.Ordinal);
    Assert.Contains("git -C $projectRoot ls-files --others --exclude-standard -- src Directory.Build.props", script, StringComparison.Ordinal);
    Assert.Contains("-p:TreadmillRunnerBuildId=$buildId", script, StringComparison.Ordinal);
    Assert.Contains("-p:InformationalVersion=\"$Version+$buildId\"", script, StringComparison.Ordinal);
    Assert.Contains("build-metadata.json", script, StringComparison.Ordinal);
    Assert.Contains("sourceRevision = $headRevision", script, StringComparison.Ordinal);
    Assert.Contains("buildId = $buildId", script, StringComparison.Ordinal);
    Assert.Contains("TreadmillRunnerBuildId", buildProps, StringComparison.Ordinal);
    Assert.Contains("dotnet workload list", script, StringComparison.Ordinal);
    Assert.Contains("wasm-tools", script, StringComparison.Ordinal);
    Assert.Contains("clean-wasm-publish.ps1", script, StringComparison.Ordinal);
    Assert.Contains("<PublishTrimmed>true</PublishTrimmed>", webProject, StringComparison.Ordinal);
    Assert.Contains("<WasmEnableHotReload>false</WasmEnableHotReload>", webProject, StringComparison.Ordinal);
    Assert.Contains("GlobalPropertiesToRemove=\"PublishTrimmed\"", gatewayProject, StringComparison.Ordinal);
  }

  [Fact]
  public void Playwright_restores_the_gateway_graph_after_cleaning_publish_state()
  {
    string script = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "playwright.ps1"));
    int cleanup = script.IndexOf("& $wasmCleaner -Configuration $Configuration", StringComparison.Ordinal);
    int restore = script.IndexOf("dotnet restore $gatewayProject --locked-mode", StringComparison.Ordinal);
    int publishArguments = script.IndexOf("$publishArguments = @(", StringComparison.Ordinal);
    int publish = script.IndexOf("& dotnet @publishArguments", StringComparison.Ordinal);

    Assert.True(cleanup >= 0, "The focused browser build must clean stale WebAssembly publish state.");
    Assert.True(restore > cleanup, "The Gateway graph must be restored after WebAssembly cleanup.");
    Assert.True(publishArguments > restore && publish > publishArguments,
      "The no-restore Gateway publish must follow the post-clean restore.");
  }

  [Fact]
  [Trait("Category", "ReleaseSmoke")]
  public void Routine_release_acceptance_is_risk_selected_and_keeps_exhaustive_browser_coverage_explicit()
  {
    string verify = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "verify-change.ps1"));
    string validate = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "validate.ps1"));
    string browser = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "playwright.ps1"));

    Assert.Contains("[switch] $Release", verify, StringComparison.Ordinal);
    Assert.Contains("if ($Full) { 'exhaustive' } else { 'release' }", verify, StringComparison.Ordinal);
    Assert.Contains("Category=Browser&Category=ReleaseSmoke", verify, StringComparison.Ordinal);
    Assert.Contains("FullyQualifiedName~TreadmillRunner.Core.Tests", verify, StringComparison.Ordinal);
    Assert.Contains("FullyQualifiedName~TreadmillRunner.Protocols.Tests", verify, StringComparison.Ordinal);
    Assert.Contains("Category!=Browser&Category!=Soak", verify, StringComparison.Ordinal);
    Assert.Contains("& $browserScript -Configuration $Configuration", verify, StringComparison.Ordinal);
    Assert.Contains("-SkipNativeWeb", verify, StringComparison.Ordinal);
    Assert.Contains("[string] $TestFilter", validate, StringComparison.Ordinal);
    Assert.Contains("-Filter $TestFilter", validate, StringComparison.Ordinal);
    Assert.Contains("[switch] $SkipNativeWeb", browser, StringComparison.Ordinal);
    Assert.Contains("if ($SkipNativeWeb)", browser, StringComparison.Ordinal);
    Assert.Contains("-p:WasmBuildNative=false", browser, StringComparison.Ordinal);
    Assert.Contains("-p:InvariantGlobalization=false", browser, StringComparison.Ordinal);
  }

  [Fact]
  public void Focused_test_runner_restores_fresh_worktrees_and_rejects_zero_matches()
  {
    string script = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "test.ps1"));

    Assert.Contains("if ($Build)", script, StringComparison.Ordinal);
    Assert.Contains("dotnet restore $solution --locked-mode", script, StringComparison.Ordinal);
    Assert.Contains("LogFilePrefix=$runStamp", script, StringComparison.Ordinal);
    Assert.Contains("the filter executed zero tests", script, StringComparison.Ordinal);
    Assert.Contains("UnitTestResult", script, StringComparison.Ordinal);
    Assert.Contains("Set-NativeProcessArguments", script, StringComparison.Ordinal);

    string browser = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "playwright.ps1"));
    Assert.Contains("Set-NativeProcessArguments", browser, StringComparison.Ordinal);
    Assert.DoesNotContain(".ArgumentList.Add", browser, StringComparison.Ordinal);
  }

  [Fact]
  public void Stable_feed_installer_verifies_trust_hash_signature_and_required_executables()
  {
    string script = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "install-stable-update-feed.ps1"));

    Assert.Contains("#Requires -RunAsAdministrator", script, StringComparison.Ordinal);
    Assert.Contains("GetRSAPublicKey", script, StringComparison.Ordinal);
    Assert.Contains("VerifyData", script, StringComparison.Ordinal);
    Assert.Contains("Get-FileHash", script, StringComparison.Ordinal);
    Assert.Contains("TreadmillRunner.Gateway.exe", script, StringComparison.Ordinal);
    Assert.Contains("TreadmillRunner.Migrations.exe", script, StringComparison.Ordinal);
    Assert.Contains("Updates\\update-helper.ps1", script, StringComparison.Ordinal);
    Assert.Contains("Updates\\service-guardian.ps1", script, StringComparison.Ordinal);
    Assert.Contains("stable.manifest.json", script, StringComparison.Ordinal);
    Assert.Contains(".feed-transaction-", script, StringComparison.Ordinal);
    Assert.Contains("Write-FeedTransactionState", script, StringComparison.Ordinal);
    Assert.Contains("Recover-StaleFeedTransaction", script, StringComparison.Ordinal);
    Assert.Contains("MarkerCreated", script, StringComparison.Ordinal);
    Assert.Contains("ReplacementStarted", script, StringComparison.Ordinal);
    Assert.Contains("Published", script, StringComparison.Ordinal);
    Assert.Contains("The stable feed maintenance marker has no recoverable transaction state", script, StringComparison.Ordinal);
    Assert.Contains("previous stable feed pair was restored", script, StringComparison.Ordinal);
    Assert.Contains("post-replacement verification", script, StringComparison.Ordinal);
    Assert.Contains("AllowedHashes", script, StringComparison.Ordinal);
    Assert.Contains("previousPackageSha256", script, StringComparison.Ordinal);
    Assert.Contains("previousManifestSha256", script, StringComparison.Ordinal);
    Assert.Contains("function Copy-DurableFile", script, StringComparison.Ordinal);
    Assert.Contains("function Get-FeedReplacementBackupPath", script, StringComparison.Ordinal);
    Assert.Contains("function Replace-DurableFile", script, StringComparison.Ordinal);
    Assert.Contains("return \"$Destination.replace-backup-$TransactionId\"", script, StringComparison.Ordinal);
    Assert.Contains("-TransactionId $TransactionId", script, StringComparison.Ordinal);
    Assert.Contains("feedReplacementUnresolvedPaths", script, StringComparison.Ordinal);
    Assert.Contains("the backup was preserved at", script, StringComparison.Ordinal);
    Assert.Contains("staleStateReplacementBackup", script, StringComparison.Ordinal);
    Assert.Contains("File]::Move($staleStateReplacementBackup, $staleStatePath)", script, StringComparison.Ordinal);
    Assert.Contains("Remove-FeedReplacementBackup -Destination $stalePackage", script, StringComparison.Ordinal);
    Assert.Contains("Remove-FeedReplacementBackup -Destination $staleManifest", script, StringComparison.Ordinal);
    Assert.Contains("@($feedReplacementUnresolvedPaths).Count -eq 0", script, StringComparison.Ordinal);
    Assert.Contains("$destinationStream.Flush($true)", script, StringComparison.Ordinal);
    Assert.Contains("Copy-DurableFile -Source $backupPackage -Destination $destinationPackage", script, StringComparison.Ordinal);
    Assert.DoesNotContain("[System.IO.File]::Replace($temporary, $Destination, $null, $true)", script, StringComparison.Ordinal);
    Assert.DoesNotContain("[System.IO.File]::Replace($temporary, $Path, $null, $true)", script, StringComparison.Ordinal);
    Assert.Contains("$validatedManifestSha256", script, StringComparison.Ordinal);
    Assert.Contains("The stable feed source changed after signature and package validation", script, StringComparison.Ordinal);
    int feedMutex = script.IndexOf("$maintenanceMutex =", StringComparison.Ordinal);
    int feedMarker = script.IndexOf("$markerBytes", StringComparison.Ordinal);
    int feedSnapshot = script.IndexOf("$hadPackage = Test-Path", StringComparison.Ordinal);
    Assert.True(feedMutex >= 0 && feedMarker > feedMutex && feedSnapshot > feedMarker,
      "feed rollback existence snapshots must be taken after the mutex and marker are held");
  }

  [Fact]
  public async Task Stable_feed_durable_replacements_supply_a_nonempty_backup_path()
  {
    string source = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "install-stable-update-feed.ps1"));
    int functionsStart = source.IndexOf("function Get-FeedSha256", StringComparison.Ordinal);
    int functionsEnd = source.IndexOf("function Remove-OwnedFeedMarker", functionsStart, StringComparison.Ordinal);
    Assert.True(functionsStart >= 0 && functionsEnd > functionsStart, "The feed durable-file functions must remain extractable for the regression harness.");

    string root = Path.Combine(Path.GetTempPath(), "TreadmillRunner.FeedReplaceTests", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    string scriptPath = Path.Combine(root, "replace-test.ps1");
    string functions = source.Substring(functionsStart, functionsEnd - functionsStart);
    string testScript = $$"""
    $ErrorActionPreference = 'Stop'
    $feedProcessStartTimeUtc = [DateTimeOffset]::UtcNow.ToString('O')
    $feedProcessPath = 'feed-replace-regression-test'
    {{functions}}
    $root = '{{root.Replace("'", "''", StringComparison.Ordinal)}}'
    $sourcePath = Join-Path $root 'source.bin'
    $destinationPath = Join-Path $root 'destination.bin'
    [System.IO.File]::WriteAllText($sourcePath, 'new')
    [System.IO.File]::WriteAllText($destinationPath, 'old')
    Copy-DurableFile -Source $sourcePath -Destination $destinationPath -TransactionId 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'
    if ([System.IO.File]::ReadAllText($destinationPath) -cne 'new') { throw 'Copy-DurableFile did not replace the existing destination.' }

    $statePath = Join-Path $root 'state.json'
    Write-FeedTransactionState -Path $statePath -TransactionId 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa' -Version '1.5.77' -PackageName 'package.zip' -Phase 'MarkerCreated'
    Write-FeedTransactionState -Path $statePath -TransactionId 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa' -Version '1.5.77' -PackageName 'package.zip' -Phase 'BackupsReady'
    $state = Get-Content -LiteralPath $statePath -Raw | ConvertFrom-Json
    if ([string]$state.phase -cne 'BackupsReady') { throw 'Write-FeedTransactionState did not replace an existing state file.' }
    if (@(Get-ChildItem -LiteralPath $root -Filter '*.replace-backup-*' -Force).Count -ne 0) { throw 'A transient replace backup was left behind.' }
    if (@(Get-ChildItem -LiteralPath $root -Filter '*.write-tmp' -Force).Count -ne 0) { throw 'A transient durable-copy file was left behind.' }
    """;
    await File.WriteAllTextAsync(scriptPath, testScript);
    try
    {
      var startInfo = new ProcessStartInfo
      {
        FileName = "powershell.exe",
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardError = true,
        RedirectStandardOutput = true,
      };
      foreach (string argument in new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", scriptPath })
        startInfo.ArgumentList.Add(argument);
      using Process process = Process.Start(startInfo)!;
      string output = await process.StandardOutput.ReadToEndAsync();
      string error = await process.StandardError.ReadToEndAsync();
      await process.WaitForExitAsync();
      Assert.True(process.ExitCode == 0, $"Stable-feed replacement regression harness failed: {error}{Environment.NewLine}{output}");
    }
    finally
    {
      if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
  }

  [Fact]
  public async Task Stable_feed_recovery_owns_missing_state_and_exact_replacement_backups()
  {
    string source = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "install-stable-update-feed.ps1"));
    int functionsStart = source.IndexOf("function Get-FeedSha256", StringComparison.Ordinal);
    int functionsEnd = source.IndexOf("function Wait-MaintenanceMutex", functionsStart, StringComparison.Ordinal);
    Assert.True(functionsStart >= 0 && functionsEnd > functionsStart, "The feed recovery functions must remain extractable for the regression harness.");

    string root = Path.Combine(Path.GetTempPath(), "TreadmillRunner.FeedRecoveryTests", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    string scriptPath = Path.Combine(root, "recovery-test.ps1");
    string functions = source.Substring(functionsStart, functionsEnd - functionsStart);
    string testScript = $$"""
    $ErrorActionPreference = 'Stop'
    $feedReplacementUnresolvedPaths = @()
    $root = '{{root.Replace("'", "''", StringComparison.Ordinal)}}'
    $updates = Join-Path $root 'updates'
    $destinationFeed = Join-Path $updates 'feed'
    $maintenanceMarkerPath = Join-Path $updates 'service-maintenance.lock'
    New-Item -ItemType Directory -Path $destinationFeed -Force | Out-Null
    {{functions}}
    function Get-FeedSha256 {
      param([Parameter(Mandatory)][string]$Path)
      $sha = [System.Security.Cryptography.SHA256]::Create()
      try { return ([System.BitConverter]::ToString($sha.ComputeHash([System.IO.File]::ReadAllBytes($Path)))).Replace('-', '').ToUpperInvariant() }
      finally { $sha.Dispose() }
    }

    $transactionOne = 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'
    $staleRootOne = Join-Path $destinationFeed ".feed-transaction-$transactionOne"
    New-Item -ItemType Directory -Path $staleRootOne -Force | Out-Null
    $packageOne = Join-Path $destinationFeed 'one.zip'
    $manifestPath = Join-Path $destinationFeed 'stable.manifest.json'
    [System.IO.File]::WriteAllText($packageOne, 'new-package-one')
    [System.IO.File]::WriteAllText($manifestPath, 'new-manifest-one')
    $replacementPackageOne = Get-FeedReplacementBackupPath -Destination $packageOne -TransactionId $transactionOne
    $replacementManifestOne = Get-FeedReplacementBackupPath -Destination $manifestPath -TransactionId $transactionOne
    [System.IO.File]::WriteAllText($replacementPackageOne, 'old-package-one')
    [System.IO.File]::WriteAllText($replacementManifestOne, 'old-manifest-one')
    $statePathOne = Join-Path $staleRootOne 'state.json'
    $stateBackupOne = Get-FeedReplacementBackupPath -Destination $statePathOne -TransactionId $transactionOne
    $stateOne = [ordered]@{
      schemaVersion = 1
      transactionId = $transactionOne
      processId = 2147483647
      processStartTimeUtc = [DateTimeOffset]::UtcNow.ToString('O')
      processPath = 'dead-feed-recovery-test'
      version = '1.5.77'
      packageName = 'one.zip'
      phase = 'Published'
      snapshotReady = $true
      hadPackage = $true
      hadManifest = $true
      packageSha256 = Get-FeedSha256 -Path $packageOne
      manifestSha256 = Get-FeedSha256 -Path $manifestPath
      previousPackageSha256 = Get-FeedSha256 -Path $replacementPackageOne
      previousManifestSha256 = Get-FeedSha256 -Path $replacementManifestOne
      temporaryPackage = ''
      temporaryManifest = ''
    }
    [System.IO.File]::WriteAllText($stateBackupOne, ($stateOne | ConvertTo-Json -Depth 10 -Compress))
    [System.IO.File]::WriteAllText($maintenanceMarkerPath, "feed $transactionOne 2147483647 $([DateTimeOffset]::UtcNow.ToString('O'))")
    Recover-StaleFeedTransaction
    if (Test-Path -LiteralPath $stateBackupOne -PathType Leaf) { throw 'The missing state replacement backup was not consumed.' }
    if (Test-Path -LiteralPath $maintenanceMarkerPath -PathType Leaf) { throw 'The published stale marker was not removed.' }
    if (Test-Path -LiteralPath $staleRootOne) { throw 'The published stale transaction root was not removed.' }
    if (Test-Path -LiteralPath $replacementPackageOne) { throw 'The exact package replacement backup was not removed.' }
    if (Test-Path -LiteralPath $replacementManifestOne) { throw 'The exact manifest replacement backup was not removed.' }

    $transactionTwo = 'cccccccccccccccccccccccccccccccc'
    $staleRootTwo = Join-Path $destinationFeed ".feed-transaction-$transactionTwo"
    New-Item -ItemType Directory -Path $staleRootTwo -Force | Out-Null
    $packageTwo = Join-Path $destinationFeed 'two.zip'
    $staleBackupTwo = Join-Path $staleRootTwo 'two.zip'
    [System.IO.File]::WriteAllText($staleBackupTwo, 'old-package-two')
    $replacementPackageTwo = Get-FeedReplacementBackupPath -Destination $packageTwo -TransactionId $transactionTwo
    [System.IO.File]::WriteAllText($replacementPackageTwo, 'old-package-two')
    $statePathTwo = Join-Path $staleRootTwo 'state.json'
    $stateTwo = [ordered]@{
      schemaVersion = 1
      transactionId = $transactionTwo
      processId = 2147483647
      processStartTimeUtc = [DateTimeOffset]::UtcNow.ToString('O')
      processPath = 'dead-feed-recovery-test'
      version = '1.5.77'
      packageName = 'two.zip'
      phase = 'ReplacementStarted'
      snapshotReady = $true
      hadPackage = $true
      hadManifest = $false
      packageSha256 = 'dddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddd'
      manifestSha256 = Get-FeedSha256 -Path $manifestPath
      previousPackageSha256 = Get-FeedSha256 -Path $staleBackupTwo
      previousManifestSha256 = 'eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee'
      temporaryPackage = ''
      temporaryManifest = ''
    }
    [System.IO.File]::WriteAllText($statePathTwo, ($stateTwo | ConvertTo-Json -Depth 10 -Compress))
    [System.IO.File]::WriteAllText($maintenanceMarkerPath, "feed $transactionTwo 2147483647 $([DateTimeOffset]::UtcNow.ToString('O'))")
    Recover-StaleFeedTransaction
    if (-not (Test-Path -LiteralPath $packageTwo -PathType Leaf)) { throw 'The missing destination was not restored from the durable transaction backup.' }
    if ([System.IO.File]::ReadAllText($packageTwo) -cne 'old-package-two') { throw 'The missing destination has the wrong recovered content.' }
    if (Test-Path -LiteralPath $replacementPackageTwo) { throw 'The exact stale replacement backup was not removed after verified restore.' }
    if (Test-Path -LiteralPath $maintenanceMarkerPath -PathType Leaf) { throw 'The replacement-started stale marker was not removed.' }
    if (Test-Path -LiteralPath $staleRootTwo) { throw 'The replacement-started stale transaction root was not removed.' }
    """;
    await File.WriteAllTextAsync(scriptPath, testScript);
    try
    {
      var startInfo = new ProcessStartInfo
      {
        FileName = "powershell.exe",
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardError = true,
        RedirectStandardOutput = true,
      };
      foreach (string argument in new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", scriptPath })
        startInfo.ArgumentList.Add(argument);
      using Process process = Process.Start(startInfo)!;
      string output = await process.StandardOutput.ReadToEndAsync();
      string error = await process.StandardError.ReadToEndAsync();
      await process.WaitForExitAsync();
      Assert.True(process.ExitCode == 0, $"Stable-feed recovery regression harness failed: {error}{Environment.NewLine}{output}");
    }
    finally
    {
      if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
  }

  [Fact]
  public void Acceptance_fixture_selector_refuses_the_daily_ProgramData_feed()
  {
    string script = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "select-update-acceptance-fixture.ps1"));

    Assert.Contains("Acceptance fixtures cannot be selected into the daily ProgramData stable feed", script, StringComparison.Ordinal);
    Assert.DoesNotContain("[string] $DestinationFeed =", script, StringComparison.Ordinal);
  }

  [Fact]
  public void Physical_acceptance_preflight_is_get_only_and_cannot_issue_a_treadmill_command()
  {
    string script = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "physical-acceptance-preflight.ps1"));

    Assert.Contains("CommandPolicy = 'GET-only", script, StringComparison.Ordinal);
    Assert.Contains("Invoke-RestMethod -Method Get", script, StringComparison.Ordinal);
    Assert.Contains("Invoke-WebRequest -Method Get", script, StringComparison.Ordinal);
    Assert.DoesNotContain("-Method Post", script, StringComparison.OrdinalIgnoreCase);
    Assert.DoesNotContain("-Method Put", script, StringComparison.OrdinalIgnoreCase);
    Assert.DoesNotContain("-Method Delete", script, StringComparison.OrdinalIgnoreCase);
    Assert.DoesNotContain("/api/live/sessions/", script, StringComparison.OrdinalIgnoreCase);
    Assert.DoesNotContain("/api/devices/scan", script, StringComparison.OrdinalIgnoreCase);
  }

  [Fact]
  public void Recovery_acceptance_wrapper_targets_only_isolated_deterministic_tests()
  {
    string script = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "verify-recovery-acceptance.ps1"));

    Assert.Contains("UpdateManagerTests", script, StringComparison.Ordinal);
    Assert.Contains("SqliteRestoreServiceTests", script, StringComparison.Ordinal);
    Assert.Contains("PersistenceBackupRoundTripTests", script, StringComparison.Ordinal);
    Assert.Contains("ReleaseScriptContractTests", script, StringComparison.Ordinal);
    Assert.DoesNotContain("Start-ScheduledTask", script, StringComparison.OrdinalIgnoreCase);
    Assert.DoesNotContain("Restart-Service", script, StringComparison.OrdinalIgnoreCase);
    Assert.DoesNotContain("Stop-Service", script, StringComparison.OrdinalIgnoreCase);
  }

  [Fact]
  public async Task Acceptance_packager_runs_under_Windows_PowerShell_5_1()
  {
    string root = Path.Combine(Path.GetTempPath(), "TreadmillRunner.ReleaseScriptTests", Guid.NewGuid().ToString("N"));
    string publish = Path.Combine(root, "publish");
    string feed = Path.Combine(root, "feed");
    string certificate = Path.Combine(root, "acceptance.cer");
    Directory.CreateDirectory(Path.Combine(publish, "Updates"));
    await File.WriteAllTextAsync(Path.Combine(publish, "TreadmillRunner.Gateway.exe"), "gateway");
    await File.WriteAllTextAsync(Path.Combine(publish, "TreadmillRunner.Migrations.exe"), "migrations");
    await File.WriteAllTextAsync(Path.Combine(publish, "Updates", "update-helper.ps1"), "helper");
    await File.WriteAllTextAsync(Path.Combine(publish, "Updates", "service-guardian.ps1"), "guardian");
    try
    {
      var startInfo = new ProcessStartInfo
      {
        FileName = "powershell.exe",
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardError = true,
        RedirectStandardOutput = true,
      };
      foreach (string argument in new[]
      {
        "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File",
        Path.Combine(ProjectRoot, "eng", "create-update-acceptance-feed.ps1"),
        "-PublishPath", publish,
        "-GoodVersion", "91.0.0",
        "-BrokenVersion", "91.0.1",
        "-FeedPath", feed,
        "-PublicCertificatePath", certificate,
      }) startInfo.ArgumentList.Add(argument);
      using Process process = Process.Start(startInfo)!;
      string output = await process.StandardOutput.ReadToEndAsync();
      string error = await process.StandardError.ReadToEndAsync();
      await process.WaitForExitAsync();
      Assert.True(process.ExitCode == 0, $"Windows PowerShell packaging failed: {error}{Environment.NewLine}{output}");
      using ZipArchive package = ZipFile.OpenRead(Path.Combine(feed, "treadmillrunner-91.0.0-win-x64.zip"));
      Assert.Contains(package.Entries, entry => entry.FullName == "Updates/update-helper.ps1");
      Assert.Contains(package.Entries, entry => entry.FullName == "Updates/service-guardian.ps1");
    }
    finally
    {
      if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
  }

  [Fact]
  public async Task Privileged_helper_reconciles_transaction_swaps_and_journal_backups()
  {
    string source = File.ReadAllText(Path.Combine(ProjectRoot, "src", "TreadmillRunner.Gateway", "Updates", "update-helper.ps1"));
    int durableStart = source.IndexOf("function Write-DurableTextFile", StringComparison.Ordinal);
    int durableEnd = source.IndexOf("function Assert-UnderRoot", durableStart, StringComparison.Ordinal);
    int journalStart = source.IndexOf("function Read-TransactionJournal", durableEnd, StringComparison.Ordinal);
    int journalEnd = source.IndexOf("function Wait-ReleaseHealth", journalStart, StringComparison.Ordinal);
    Assert.True(durableStart >= 0 && durableEnd > durableStart && journalStart > durableEnd && journalEnd > journalStart,
      "The helper durable-file and journal functions must remain extractable for the regression harness.");

    string root = Path.Combine(Path.GetTempPath(), "TreadmillRunner.HelperReplaceTests", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    string scriptPath = Path.Combine(root, "helper-recovery-test.ps1");
    string durableFunctions = source.Substring(durableStart, durableEnd - durableStart);
    string journalFunctions = source.Substring(journalStart, journalEnd - journalStart);
    string testScript = $$"""
    $ErrorActionPreference = 'Stop'
    function Get-FileSha256 {
      param([Parameter(Mandatory)][string]$Path)
      $sha = [System.Security.Cryptography.SHA256]::Create()
      try { return ([System.BitConverter]::ToString($sha.ComputeHash([System.IO.File]::ReadAllBytes($Path)))).Replace('-', '').ToUpperInvariant() }
      finally { $sha.Dispose() }
    }
    function New-MaintenanceMutex { return [System.Threading.Mutex]::new($false, 'Local\TreadmillRunner.HelperReplaceRegression') }
    function Wait-MaintenanceMutex {
      param([Parameter(Mandatory)][System.Threading.Mutex]$Mutex, [int]$TimeoutMilliseconds = 30000)
      try { return $Mutex.WaitOne($TimeoutMilliseconds) }
      catch [System.Threading.AbandonedMutexException] { return $true }
    }
    {{durableFunctions}}
    {{journalFunctions}}
    $root = '{{root.Replace("'", "''", StringComparison.Ordinal)}}'

    $durable = Join-Path $root 'durable.bin'
    $destination = Join-Path $root 'destination.bin'
    $swap = Join-Path $root 'destination.swap'
    [System.IO.File]::WriteAllText($durable, 'old')
    [System.IO.File]::WriteAllText($swap, 'new')
    $expectedHash = Get-FileSha256 -Path $durable
    Reconcile-TransactionSwap -Destination $destination -ReplacementBackupPath $swap -DurableSourcePath $durable -ExpectedHash $expectedHash
    if ([System.IO.File]::ReadAllText($destination) -cne 'old' -or (Test-Path -LiteralPath $swap)) {
      throw 'A missing destination was not restored from its verified durable source.'
    }

    [System.IO.File]::WriteAllText($destination, 'new')
    [System.IO.File]::WriteAllText($swap, 'newer')
    Reconcile-TransactionSwap -Destination $destination -ReplacementBackupPath $swap -DurableSourcePath $durable -ExpectedHash $expectedHash
    if ([System.IO.File]::ReadAllText($destination) -cne 'old' -or (Test-Path -LiteralPath $swap)) {
      throw 'A mismatched destination was not restored from its verified durable source.'
    }

    $transaction = 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'
    $version = '1.5.78'
    $journal = Join-Path $root 'transaction.json'
    $journalSwap = "$journal.replace-backup"
    $activated = [ordered]@{
      schemaVersion = 1
      transactionId = $transaction
      version = $version
      state = 'Activated'
      occurredAtUtc = [DateTimeOffset]::UtcNow.ToString('O')
      reason = 'regression'
    } | ConvertTo-Json
    [System.IO.File]::WriteAllText($journalSwap, $activated)
    Reconcile-JournalSwap -Path $journal -TransactionId $transaction -Version $version
    $restored = Read-TransactionJournal -Path $journal -TransactionId $transaction -Version $version
    if ([string]$restored.state -cne 'Activated' -or (Test-Path -LiteralPath $journalSwap)) {
      throw 'The missing Activated journal was not restored before classification.'
    }

    [System.IO.File]::WriteAllText($journalSwap, $activated)
    Write-JournalPayload -Path $journal -TransactionId $transaction -Version $version -State 'RolledBack' -Reason 'retry'
    $rewritten = Read-TransactionJournal -Path $journal -TransactionId $transaction -Version $version
    if ([string]$rewritten.state -cne 'RolledBack' -or (Test-Path -LiteralPath $journalSwap)) {
      throw 'A surviving journal swap wedged the next durable journal write.'
    }
    """;
    await File.WriteAllTextAsync(scriptPath, testScript);
    try
    {
      var startInfo = new ProcessStartInfo
      {
        FileName = "powershell.exe",
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardError = true,
        RedirectStandardOutput = true,
      };
      foreach (string argument in new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", scriptPath })
        startInfo.ArgumentList.Add(argument);
      using Process process = Process.Start(startInfo)!;
      string output = await process.StandardOutput.ReadToEndAsync();
      string error = await process.StandardError.ReadToEndAsync();
      await process.WaitForExitAsync();
      Assert.True(process.ExitCode == 0, $"Privileged-helper replacement recovery harness failed: {error}{Environment.NewLine}{output}");
    }
    finally
    {
      if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
  }

  [Fact]
  public async Task Privileged_helper_cleans_only_a_markerless_prestart_terminal_rollback_plan()
  {
    string source = File.ReadAllText(Path.Combine(ProjectRoot, "src", "TreadmillRunner.Gateway", "Updates", "update-helper.ps1"));
    int guardStart = source.IndexOf("function Assert-UnderRoot", StringComparison.Ordinal);
    int guardEnd = source.IndexOf("function Write-Journal", guardStart, StringComparison.Ordinal);
    int journalStart = source.IndexOf("function Read-TransactionJournal", guardEnd, StringComparison.Ordinal);
    int journalEnd = source.IndexOf("function Write-JournalPayload", journalStart, StringComparison.Ordinal);
    int mutexStart = source.IndexOf("function New-MaintenanceMutex", journalEnd, StringComparison.Ordinal);
    int mutexEnd = source.IndexOf("function Invoke-StaleUpdateRecovery", mutexStart, StringComparison.Ordinal);
    int staleStart = mutexEnd;
    int staleEnd = source.IndexOf("function Invoke-InfrastructureRefresh", staleStart, StringComparison.Ordinal);
    Assert.True(guardStart >= 0 && guardEnd > guardStart && journalStart > guardEnd && journalEnd > journalStart &&
      mutexStart > journalEnd && mutexEnd > mutexStart && staleEnd > staleStart,
      "The helper recovery functions must remain extractable for the terminal rollback regression harness.");
    int markerRefresh = source.IndexOf("# The marker was sampled before waiting for the mutex.", mutexStart, StringComparison.Ordinal);
    int journalClassification = source.IndexOf("if (-not $markerExists -and $null -eq $journal)", markerRefresh, StringComparison.Ordinal);
    Assert.True(markerRefresh >= 0 && journalClassification > markerRefresh,
      "Stale recovery must refresh the maintenance marker after acquiring its mutex and before journal classification.");

    string root = Path.Combine(Path.GetTempPath(), "TreadmillRunner.TerminalRollbackTests", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    string scriptPath = Path.Combine(root, "terminal-rollback-test.ps1");
    string guards = source.Substring(guardStart, guardEnd - guardStart);
    string journal = source.Substring(journalStart, journalEnd - journalStart);
    string isolatedMutexName = $"Local\\TreadmillRunner.TerminalRollbackTests.{Guid.NewGuid():N}";
    string mutex = source.Substring(mutexStart, mutexEnd - mutexStart)
      .Replace("'Global\\TreadmillRunnerGateway.Maintenance'", $"'{isolatedMutexName}'", StringComparison.Ordinal);
    Assert.DoesNotContain("Global\\TreadmillRunnerGateway.Maintenance", mutex, StringComparison.Ordinal);
    string stale = source.Substring(staleStart, staleEnd - staleStart);
    string testScript = $$"""
    $ErrorActionPreference = 'Stop'
    {{guards}}
    {{journal}}
    {{mutex}}
    {{stale}}
    $root = '{{root.Replace("'", "''", StringComparison.Ordinal)}}'
    $installRoot = Join-Path $root 'install'
    $releaseRoot = Join-Path $installRoot 'releases'
    $updaterRoot = Join-Path $installRoot 'updater'
    $dataRoot = Join-Path $root 'data'
    $planRoot = Join-Path $dataRoot 'updates\plans'
    $planPath = Join-Path $planRoot 'pending-activation.json'
    $transaction = 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'
    $version = '1.5.79'
    $journalPath = Join-Path $planRoot "transaction-$transaction.json"
    $markerPath = Join-Path $dataRoot 'updates\service-maintenance.lock'
    $preconditionPath = Join-Path $updaterRoot ".update-preconditions-$transaction.json"
    $incomingPath = Join-Path $releaseRoot ".incoming-$transaction"
    $newReleasePath = Join-Path $releaseRoot $version
    $databasePath = Join-Path $dataRoot 'data\treadmillrunner.db'
    $databaseBackupPath = Join-Path $dataRoot "backups\pre-update-$transaction.db"
    $helperPath = Join-Path $updaterRoot 'update-helper.ps1'
    $guardianPath = Join-Path $updaterRoot 'service-guardian.ps1'
    New-Item -ItemType Directory -Force -Path $planRoot, $updaterRoot, (Split-Path -Parent $databasePath) | Out-Null

    function Write-Plan([string]$tx = $transaction, [string]$v = $version) {
      [ordered]@{ TransactionId = $tx; Version = $v } | ConvertTo-Json | Set-Content -LiteralPath $planPath -Encoding UTF8
    }
    function Write-Journal([string]$state = 'RolledBack', [string]$tx = $transaction, [string]$v = $version) {
      [ordered]@{ schemaVersion = 1; transactionId = $tx; version = $v; state = $state; occurredAtUtc = [DateTimeOffset]::UtcNow.ToString('O'); reason = 'regression' } |
        ConvertTo-Json | Set-Content -LiteralPath $journalPath -Encoding UTF8
    }
    function Recover {
      Invoke-StaleUpdateRecovery -TransactionId $transaction -ExpectedVersion $version -PlanPath $planPath `
        -JournalPath $journalPath -MaintenanceMarkerPath $markerPath -PreconditionPath $preconditionPath `
        -IncomingPath $incomingPath -NewReleasePath $newReleasePath -DatabasePath $databasePath `
        -DatabaseBackupPath $databaseBackupPath -HelperPath $helperPath -GuardianPath $guardianPath `
        -UpdaterRoot $updaterRoot -ReleaseRoot $releaseRoot -HealthUrl 'http://127.0.0.1:1/ready' `
        -ServiceName 'TreadmillRunnerGateway'
    }

    Write-Plan
    Write-Journal
    if (-not (Recover) -or (Test-Path -LiteralPath $planPath) -or -not (Test-Path -LiteralPath $journalPath)) {
      throw 'A clean markerless terminal rollback did not remove only its pending plan.'
    }

    Write-Plan
    Write-Journal -state 'Activating'
    try { Recover; throw 'A nonterminal markerless journal was recovered.' } catch { if (-not (Test-Path -LiteralPath $planPath)) { throw } }

    Write-Plan -v '1.5.80'
    Write-Journal
    try { Recover; throw 'A plan/journal mismatch was recovered.' } catch { if (-not (Test-Path -LiteralPath $planPath)) { throw } }

    Write-Plan
    Write-Journal
    $readyPath = Join-Path $updaterRoot ".update-ready-$transaction.token"
    [System.IO.File]::WriteAllText($readyPath, 'artifact')
    try { Recover; throw 'A terminal rollback with mutation residue was recovered.' } catch { if (-not (Test-Path -LiteralPath $planPath)) { throw } }
    Remove-Item -LiteralPath $readyPath -Force
    'Terminal rollback recovery smoke OK'
    """;
    await File.WriteAllTextAsync(scriptPath, testScript);
    try
    {
      var startInfo = new ProcessStartInfo
      {
        FileName = "powershell.exe",
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardError = true,
        RedirectStandardOutput = true,
      };
      foreach (string argument in new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", scriptPath })
        startInfo.ArgumentList.Add(argument);
      using Process process = Process.Start(startInfo)!;
      string output = await process.StandardOutput.ReadToEndAsync();
      string error = await process.StandardError.ReadToEndAsync();
      await process.WaitForExitAsync();
      Assert.True(process.ExitCode == 0, $"Terminal rollback recovery harness failed: {error}{Environment.NewLine}{output}");
    }
    finally
    {
      if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
  }

  [Fact]
  public void Privileged_helper_derives_trust_and_roots_from_protected_arguments()
  {
    string helper = File.ReadAllText(Path.Combine(ProjectRoot, "src", "TreadmillRunner.Gateway", "Updates", "update-helper.ps1"));
    string manager = File.ReadAllText(Path.Combine(ProjectRoot, "src", "TreadmillRunner.Gateway", "Updates", "UpdateManager.cs"));

    Assert.Contains("Join-Path $updaterRoot 'signing.cer'", helper, StringComparison.Ordinal);
    Assert.Contains("^[0-9a-f]{32}$", helper, StringComparison.Ordinal);
    Assert.Contains("preparation artifacts left before the first risky mutation", helper, StringComparison.Ordinal);
    Assert.Contains("$currentVersionText = Split-Path -Leaf $currentReleasePath", helper, StringComparison.Ordinal);
    Assert.Contains("function Get-ServiceExecutablePath", helper, StringComparison.Ordinal);
    Assert.Contains("function Restore-ServiceImageSafely", helper, StringComparison.Ordinal);
    Assert.Contains("TargetImagePath", helper, StringComparison.Ordinal);
    Assert.Contains("current gateway service image changed outside this update transaction", helper, StringComparison.Ordinal);
    Assert.Contains("The Windows Service ImagePath is not a single executable path", helper, StringComparison.Ordinal);
    Assert.DoesNotContain("$previousImagePath.Split(' ')[0]", helper, StringComparison.Ordinal);
    Assert.DoesNotContain("GetAssemblyName($currentExecutable)", helper, StringComparison.Ordinal);
    Assert.DoesNotContain("$plan.SigningCertificatePath", helper, StringComparison.Ordinal);
    Assert.DoesNotContain("SigningCertificatePath =", manager, StringComparison.Ordinal);
    Assert.Contains("service-maintenance.lock", helper, StringComparison.Ordinal);
    Assert.Contains("$maintenanceMarkerCreated", helper, StringComparison.Ordinal);
    Assert.Contains("InfrastructureRefresh", helper, StringComparison.Ordinal);
    Assert.Contains("RefreshExpectedHelperHash", helper, StringComparison.Ordinal);
    Assert.Contains("The pinned certificate or protected task actions changed", helper, StringComparison.Ordinal);
    Assert.Contains("Write-JournalPayload", helper, StringComparison.Ordinal);
    Assert.Contains("function Write-DurableTextFile", helper, StringComparison.Ordinal);
    Assert.Contains("function Replace-DurableFile", helper, StringComparison.Ordinal);
    Assert.Contains("$stream.Flush($true)", helper, StringComparison.Ordinal);
    Assert.DoesNotContain("[System.IO.File]::Replace($temporary, $Path, $null, $true)", helper, StringComparison.Ordinal);
    Assert.DoesNotContain("[System.IO.File]::Replace($temporary, $Destination, $null, $true)", helper, StringComparison.Ordinal);
    Assert.Contains("Invoke-StaleUpdateRecovery", helper, StringComparison.Ordinal);
    Assert.Contains("parentProcessStartTicks", helper, StringComparison.Ordinal);
    Assert.Contains("before the child claimed transaction ownership", helper, StringComparison.Ordinal);
    Assert.Contains("Interrupted-update database sidecars remained after recovery", helper, StringComparison.Ordinal);
    Assert.Contains(".update-helper-$TransactionId.backup", helper, StringComparison.Ordinal);
    Assert.Contains("Start-Process -FilePath 'powershell.exe'", helper, StringComparison.Ordinal);
    Assert.Contains("RefreshReadyPath", helper, StringComparison.Ordinal);
    Assert.Contains("RefreshReadyToken", helper, StringComparison.Ordinal);
    Assert.Contains("RefreshCompletionPath", helper, StringComparison.Ordinal);
    Assert.Contains("Wait-RefreshCompletionAcknowledgement", helper, StringComparison.Ordinal);
    Assert.Contains("Wait-RefreshChildReady", helper, StringComparison.Ordinal);
    Assert.Contains("Wait-RefreshChildOwnership", helper, StringComparison.Ordinal);
    Assert.Contains("Wait-RefreshChildTerminal", helper, StringComparison.Ordinal);
    Assert.Contains("Wait-Process -Id $Process.Id -Timeout 10", helper, StringComparison.Ordinal);
    Assert.Contains("Read-RefreshTerminalState", helper, StringComparison.Ordinal);
    Assert.DoesNotContain("Wait-ParentProcessExit", helper, StringComparison.Ordinal);
    Assert.Contains("$refreshChildRolledBack", helper, StringComparison.Ordinal);
    Assert.Contains("$activationCompleted", helper, StringComparison.Ordinal);
    Assert.Contains("Complete-ActivatedParentCleanup", helper, StringComparison.Ordinal);
    Assert.Contains("The activation journal no longer records the expected Activated transaction", helper, StringComparison.Ordinal);
    Assert.Contains("The protected updater child did not complete within", helper, StringComparison.Ordinal);
    Assert.Contains("Stop-Process -Id $refreshChildProcess.Id", helper, StringComparison.Ordinal);
    Assert.Contains("if (-not $Process.HasExited)", helper, StringComparison.Ordinal);
    Assert.Contains("Reconcile once more outside the timed loop", helper, StringComparison.Ordinal);
    Assert.Contains("$finalChildState = Read-RefreshTerminalState", helper, StringComparison.Ordinal);
    Assert.Contains("if ($refreshChildRolledBack -and $rollbackCompleted) { throw }", helper, StringComparison.Ordinal);
    int finalChildExitCheck = helper.LastIndexOf("if (-not $refreshChildProcess.HasExited)", StringComparison.Ordinal);
    int finalChildJournalRead = helper.LastIndexOf("$finalChildState = Read-RefreshTerminalState", StringComparison.Ordinal);
    int parentRollbackMutation = helper.LastIndexOf("if ($serviceMutationStarted -or $newReleasePromoted)", StringComparison.Ordinal);
    Assert.True(finalChildExitCheck >= 0 && finalChildJournalRead > finalChildExitCheck && parentRollbackMutation > finalChildJournalRead);
    Assert.Contains("recovery artifacts were preserved", helper, StringComparison.Ordinal);
    Assert.Contains("parent rollback was not started", helper, StringComparison.Ordinal);
    Assert.Contains("Copy-DurableFile -Source $helperBackupPath -Destination $helperTarget", helper, StringComparison.Ordinal);
    Assert.Contains("Copy-DurableFile -Source $guardianBackupPath -Destination $guardianTarget", helper, StringComparison.Ordinal);
    Assert.Contains("The parent could not reacquire the maintenance lock for rollback", helper, StringComparison.Ordinal);
    Assert.Contains("New-MaintenanceMutex", helper, StringComparison.Ordinal);
    Assert.Contains("Remove-FailedRelease", helper, StringComparison.Ordinal);
    Assert.Contains("$terminalCleanupAllowed", helper, StringComparison.Ordinal);
    Assert.Contains("if ($activationJournaled)", helper, StringComparison.Ordinal);
    Assert.Contains("must never turn success into rollback", helper, StringComparison.Ordinal);
    Assert.Contains("updatePrincipalRunLevel", helper, StringComparison.Ordinal);
    Assert.Contains("RefreshOwnershipPath", helper, StringComparison.Ordinal);
    Assert.Contains("RefreshOwnershipToken", helper, StringComparison.Ordinal);
    Assert.Contains("RefreshIncomingPath", helper, StringComparison.Ordinal);
    Assert.Contains("transactionStarted", helper, StringComparison.Ordinal);
    Assert.Contains("removed only the transaction-owned incoming workspace", helper, StringComparison.Ordinal);
    Assert.Contains("$databaseMutationPath", helper, StringComparison.Ordinal);
    Assert.Contains("$helperBackupPath", helper, StringComparison.Ordinal);
    Assert.Contains("$guardianBackupPath", helper, StringComparison.Ordinal);
    int expectedHash = helper.IndexOf("$helperExpectedHash = Get-FileSha256", StringComparison.Ordinal);
    int durablePrecondition = helper.IndexOf("Write-DurableTextFile -Path $preconditionPath", StringComparison.Ordinal);
    Assert.True(expectedHash >= 0 && durablePrecondition > expectedHash);
    int durableActivating = helper.LastIndexOf("Write-Journal -Path $journalPath -State 'Activating'", StringComparison.Ordinal);
    int riskyServiceStop = helper.LastIndexOf("Stop-Service -Name $serviceName -Force", StringComparison.Ordinal);
    Assert.True(durableActivating >= 0 && riskyServiceStop > durableActivating);
    Assert.Contains("$maintenanceMutex.ReleaseMutex()", helper, StringComparison.Ordinal);
  }

  [Fact]
  public void Service_installer_creates_the_maintenance_marker_inside_its_cleanup_scope()
  {
    string script = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "install-gateway-service.ps1"));
    int tryStart = script.IndexOf("try\n{", StringComparison.Ordinal);
    if (tryStart < 0) tryStart = script.IndexOf("try {", StringComparison.Ordinal);
    int markerWrite = script.IndexOf("$maintenanceMarkerPath,", StringComparison.Ordinal);
    int finallyStart = script.IndexOf("finally", markerWrite, StringComparison.Ordinal);
    Assert.True(tryStart >= 0 && markerWrite > tryStart && finallyStart > markerWrite);
    Assert.Contains("targetReleaseOwned", script, StringComparison.Ordinal);
    Assert.Contains("serviceInstallStarted", script, StringComparison.Ordinal);
    Assert.Contains("Remove-Item -LiteralPath $targetRelease -Recurse -Force", script, StringComparison.Ordinal);
  }

  [Fact]
  public async Task Protected_helper_rejects_refresh_paths_outside_fixed_roots_before_mutation()
  {
    string root = Path.Combine(Path.GetTempPath(), "TreadmillRunner.HelperContract", Guid.NewGuid().ToString("N"));
    string install = Path.Combine(root, "install");
    string data = Path.Combine(root, "data");
    Directory.CreateDirectory(Path.Combine(install, "updater"));
    Directory.CreateDirectory(Path.Combine(install, "releases", "1.0.0"));
    Directory.CreateDirectory(Path.Combine(data, "updates", "plans"));
    Directory.CreateDirectory(Path.Combine(data, "backups"));
    string tx = new string('a', 32);
    string sourceHelper = Path.Combine(ProjectRoot, "src", "TreadmillRunner.Gateway", "Updates", "update-helper.ps1");
    string helper = Path.Combine(install, "updater", "update-helper.ps1");
    string stagedHelper = Path.Combine(install, "updater", $".update-helper-{tx}.tmp.ps1");
    File.Copy(sourceHelper, helper);
    File.Copy(sourceHelper, stagedHelper);
    var startInfo = new ProcessStartInfo
    {
      FileName = "powershell.exe",
      UseShellExecute = false,
      CreateNoWindow = true,
      RedirectStandardError = true,
      RedirectStandardOutput = true,
    };
    foreach (string argument in new[]
    {
      "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", stagedHelper,
      "-InfrastructureRefresh", "-InstallRoot", install, "-DataRoot", data,
      "-PlanPath", Path.Combine(data, "updates", "plans", "pending-activation.json"),
      "-RefreshTransactionId", tx, "-RefreshExpectedVersion", "2.0.0",
      "-RefreshNewReleasePath", Path.Combine(root, "outside-release"),
      "-RefreshIncomingPath", Path.Combine(install, "releases", $".incoming-{tx}"),
      "-RefreshPreviousImagePath", Path.Combine(install, "releases", "1.0.0", "TreadmillRunner.Gateway.exe"),
      "-RefreshDatabaseBackupPath", Path.Combine(data, "backups", $"pre-update-{tx}.db"),
      "-RefreshJournalPath", Path.Combine(data, "updates", "plans", $"transaction-{tx}.json"),
      "-RefreshMaintenanceMarkerPath", Path.Combine(data, "updates", "service-maintenance.lock"),
      "-RefreshHelperPath", Path.Combine(install, "updater", "update-helper.ps1"),
      "-RefreshGuardianPath", Path.Combine(install, "updater", "service-guardian.ps1"),
      "-RefreshReadyPath", Path.Combine(install, "updater", $".update-ready-{tx}.token"),
      "-RefreshReadyToken", "contract-token",
      "-RefreshStartPath", Path.Combine(install, "updater", $".update-start-{tx}.token"),
      "-RefreshStartToken", "contract-start-token",
      "-RefreshCompletionPath", Path.Combine(install, "updater", $".update-completion-{tx}.token"),
      "-RefreshCompletionToken", "contract-completion-token",
      "-RefreshOwnershipPath", Path.Combine(install, "updater", $".update-ownership-{tx}.token"),
      "-RefreshOwnershipToken", "contract-ownership-token",
      "-RefreshDatabaseMutationPath", Path.Combine(install, "updater", $".update-database-{tx}.token"),
      "-RefreshDatabaseMutationToken", "contract-database-token",
      "-RefreshExpectedHelperHash", new string('0', 64),
      "-RefreshExpectedGuardianHash", new string('0', 64),
      "-RefreshPreconditionPath", Path.Combine(install, "updater", $".update-preconditions-{tx}.json"),
    }) startInfo.ArgumentList.Add(argument);
    try
    {
      using Process process = Process.Start(startInfo)!;
      string output = await process.StandardOutput.ReadToEndAsync();
      string error = await process.StandardError.ReadToEndAsync();
      await process.WaitForExitAsync();
      Assert.NotEqual(0, process.ExitCode);
      Assert.Contains("New release path is outside its fixed update path contract", $"{output}{error}", StringComparison.Ordinal);
      Assert.False(File.Exists(Path.Combine(data, "updates", "service-maintenance.lock")));
      Assert.False(File.Exists(Path.Combine(install, "updater", $".update-ready-{tx}.token")));
      Assert.False(File.Exists(Path.Combine(install, "updater", $".update-ownership-{tx}.token")));
    }
    finally
    {
      if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
  }

  [Fact]
  public async Task Protected_helper_refresh_transport_preserves_previous_executable_with_spaces()
  {
    string helper = File.ReadAllText(Path.Combine(ProjectRoot, "src", "TreadmillRunner.Gateway", "Updates", "update-helper.ps1"));
    Assert.Contains("('.update-helper-' + $transactionId + '.tmp.ps1')", helper, StringComparison.Ordinal);
    Assert.Contains("'-File', ('\"{0}\"' -f $helperRefreshPath)", helper, StringComparison.Ordinal);
    Assert.Contains("'-RefreshPreviousImagePath', ('\"{0}\"' -f $currentExecutable)", helper, StringComparison.Ordinal);
    Assert.DoesNotContain("'-RefreshPreviousImagePath', ('\"{0}\"' -f $previousImagePath)", helper, StringComparison.Ordinal);
    Assert.Contains("$preconditionPreviousExecutable = Get-ServiceExecutablePath", helper, StringComparison.Ordinal);
    Assert.Contains("$PreviousImagePath = '\"{0}\"' -f $expectedPreviousExecutable", helper, StringComparison.Ordinal);

    string root = Path.Combine(Path.GetTempPath(), "TreadmillRunner.RefreshTransport", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    string capturePath = Path.Combine(root, "capture.ps1");
    string launcherPath = Path.Combine(root, "launcher.ps1");
    string outputPath = Path.Combine(root, "bound-value.txt");
    string expected = @"C:\Program Files\TreadmillRunner\releases\1.5.76\TreadmillRunner.Gateway.exe";
    await File.WriteAllTextAsync(capturePath, """
param([string]$RefreshPreviousImagePath, [string]$OutPath)
Set-Content -LiteralPath $OutPath -Value $RefreshPreviousImagePath -NoNewline
""");
    string launcher = """
$expected = '__EXPECTED__'
$arguments = @(
  '-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass',
  '-File', ('"{0}"' -f '__CAPTURE__'),
  '-RefreshPreviousImagePath', ('"{0}"' -f $expected),
  '-OutPath', ('"{0}"' -f '__OUTPUT__')
)
$child = Start-Process -FilePath 'powershell.exe' -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
if ($child.ExitCode -ne 0) { throw "Nested capture exited with $($child.ExitCode)." }
"""
      .Replace("__EXPECTED__", expected.Replace("'", "''"), StringComparison.Ordinal)
      .Replace("__CAPTURE__", capturePath.Replace("'", "''"), StringComparison.Ordinal)
      .Replace("__OUTPUT__", outputPath.Replace("'", "''"), StringComparison.Ordinal);
    await File.WriteAllTextAsync(launcherPath, launcher);
    try
    {
      var startInfo = new ProcessStartInfo
      {
        FileName = "powershell.exe",
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardError = true,
        RedirectStandardOutput = true,
      };
      foreach (string argument in new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", launcherPath })
        startInfo.ArgumentList.Add(argument);
      using Process process = Process.Start(startInfo)!;
      string stdout = await process.StandardOutput.ReadToEndAsync();
      string stderr = await process.StandardError.ReadToEndAsync();
      await process.WaitForExitAsync();
      Assert.True(process.ExitCode == 0, $"Nested refresh transport harness failed: {stderr}{Environment.NewLine}{stdout}");
      Assert.Equal(expected, await File.ReadAllTextAsync(outputPath));
    }
    finally
    {
      if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
  }

  [Fact]
  public void Protected_helper_refresh_caches_task_contract_reads_but_rechecks_after_mutex()
  {
    string helper = File.ReadAllText(Path.Combine(ProjectRoot, "src", "TreadmillRunner.Gateway", "Updates", "update-helper.ps1"));

    Assert.Equal(3, helper.Split("Get-ScheduledTask -TaskName 'TreadmillRunnerUpdate' -ErrorAction Stop", StringSplitOptions.None).Length - 1);
    Assert.Equal(3, helper.Split("Get-ScheduledTask -TaskName 'TreadmillRunnerGuardian' -ErrorAction Stop", StringSplitOptions.None).Length - 1);

    int readySignal = helper.IndexOf("Write-RefreshReady -Path $ReadyPath -Token $ReadyToken", StringComparison.Ordinal);
    int mutexAcquired = helper.IndexOf("$maintenanceMutexHeld = $true", readySignal, StringComparison.Ordinal);
    int freshUpdateTask = helper.IndexOf("$updateTask = Get-ScheduledTask -TaskName 'TreadmillRunnerUpdate'", mutexAcquired, StringComparison.Ordinal);
    int freshGuardianTask = helper.IndexOf("$guardianTask = Get-ScheduledTask -TaskName 'TreadmillRunnerGuardian'", mutexAcquired, StringComparison.Ordinal);
    Assert.True(readySignal >= 0 && mutexAcquired > readySignal && freshUpdateTask > mutexAcquired && freshGuardianTask > freshUpdateTask);

    foreach (string pinnedField in new[]
    {
      "$updateTask.Actions.Execute -ne [string]$preconditions.updateExecute",
      "$updateTask.Actions.Arguments -ne [string]$preconditions.updateArguments",
      "$updateTask.Principal.UserId -ne [string]$preconditions.updatePrincipalUserId",
      "$updateTask.Principal.LogonType -ne [string]$preconditions.updatePrincipalLogonType",
      "$updateTask.Principal.RunLevel -ne [string]$preconditions.updatePrincipalRunLevel",
      "$guardianTask.Actions.Execute -ne [string]$preconditions.guardianExecute",
      "$guardianTask.Actions.Arguments -ne [string]$preconditions.guardianArguments",
      "$guardianTask.Principal.UserId -ne [string]$preconditions.guardianPrincipalUserId",
      "$guardianTask.Principal.LogonType -ne [string]$preconditions.guardianPrincipalLogonType",
      "$guardianTask.Principal.RunLevel -ne [string]$preconditions.guardianPrincipalRunLevel",
    })
    {
      Assert.Equal(2, helper.Split(pinnedField, StringSplitOptions.None).Length - 1);
    }
  }

  [Fact]
  public async Task Protected_helper_hashing_does_not_require_powershell_module_autoload()
  {
    string source = File.ReadAllText(Path.Combine(ProjectRoot, "src", "TreadmillRunner.Gateway", "Updates", "update-helper.ps1"));
    int functionStart = source.IndexOf("function Get-FileSha256", StringComparison.Ordinal);
    int functionEnd = source.IndexOf("function Get-ServiceExecutablePath", functionStart, StringComparison.Ordinal);
    Assert.True(functionStart >= 0 && functionEnd > functionStart);
    Assert.DoesNotContain("Get-FileHash", source, StringComparison.Ordinal);

    string root = Path.Combine(Path.GetTempPath(), "TreadmillRunner.HelperHash", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    string payloadPath = Path.Combine(root, "payload.bin");
    string scriptPath = Path.Combine(root, "hash-without-modules.ps1");
    byte[] payload = "nested protected helper hash"u8.ToArray();
    await File.WriteAllBytesAsync(payloadPath, payload);
    string expected = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(payload));
    string function = source[functionStart..functionEnd];
    string harness = $$"""
$PSModuleAutoloadingPreference = 'None'
{{function}}
$actual = Get-FileSha256 -Path '{{payloadPath.Replace("'", "''", StringComparison.Ordinal)}}'
if ($actual -cne '{{expected}}') { throw "Unexpected SHA-256: $actual" }
""";
    await File.WriteAllTextAsync(scriptPath, harness);
    try
    {
      var startInfo = new ProcessStartInfo
      {
        FileName = "powershell.exe",
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardError = true,
        RedirectStandardOutput = true,
      };
      foreach (string argument in new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", scriptPath })
        startInfo.ArgumentList.Add(argument);
      using Process process = Process.Start(startInfo)!;
      string stdout = await process.StandardOutput.ReadToEndAsync();
      string stderr = await process.StandardError.ReadToEndAsync();
      await process.WaitForExitAsync();
      Assert.True(process.ExitCode == 0, $"Protected helper hashing required module autoload: {stderr}{Environment.NewLine}{stdout}");
    }
    finally
    {
      if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
  }

  [Fact]
  public async Task Deployment_timestamp_conversion_preserves_zoned_calendar_values_under_Belgian_culture()
  {
    string source = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "run-deployment.ps1"));
    int functionStart = source.IndexOf("function Convert-ToUtcDateTimeOffset", StringComparison.Ordinal);
    int functionEnd = source.IndexOf("function Get-ActivationFailureEvidence", functionStart, StringComparison.Ordinal);
    Assert.True(functionStart >= 0 && functionEnd > functionStart);
    string function = source[functionStart..functionEnd];
    string root = Path.Combine(Path.GetTempPath(), "TreadmillRunner.TimestampContract", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    string scriptPath = Path.Combine(root, "timestamp-conversion.ps1");
    string testScript = function + """

[Threading.Thread]::CurrentThread.CurrentCulture = [Globalization.CultureInfo]::GetCultureInfo('nl-BE')
$typedLocal = [DateTime]::SpecifyKind([DateTime]::new(2026, 9, 10, 5, 4, 11), [DateTimeKind]::Local)
$typedResult = Convert-ToUtcDateTimeOffset -Value $typedLocal -Name 'typed task timestamp'
if ($typedResult.Month -ne 9 -or $typedResult.Day -ne 10) { throw "Typed DateTime calendar fields were changed: $typedResult" }
$isoResult = Convert-ToUtcDateTimeOffset -Value '2026-09-10T05:04:11+02:00' -Name 'ISO journal timestamp'
if ($isoResult.UtcDateTime.ToString('O') -cne '2026-09-10T03:04:11.0000000Z') { throw "ISO timestamp was not converted invariantly: $($isoResult.UtcDateTime.ToString('O'))" }
$unspecifiedRejected = $false
try {
  Convert-ToUtcDateTimeOffset -Value ([DateTime]::SpecifyKind([DateTime]::new(2026, 9, 10, 5, 4, 11), [DateTimeKind]::Unspecified)) -Name 'unspecified timestamp' | Out-Null
}
catch { $unspecifiedRejected = $_.Exception.Message -like '*no timezone information*' }
if (-not $unspecifiedRejected) { throw 'An Unspecified DateTime was accepted without timezone evidence.' }
$cultureShapedRejected = $false
try { Convert-ToUtcDateTimeOffset -Value '09/10/2026 05:04:11' -Name 'culture-shaped timestamp' | Out-Null }
catch { $cultureShapedRejected = $_.Exception.Message -like '*zoned ISO-8601 timestamp*' }
if (-not $cultureShapedRejected) { throw 'A culture-shaped timestamp was accepted.' }
""";
    await File.WriteAllTextAsync(scriptPath, testScript);
    try
    {
      var startInfo = new ProcessStartInfo
      {
        FileName = "powershell.exe",
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardError = true,
        RedirectStandardOutput = true,
      };
      foreach (string argument in new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", scriptPath })
        startInfo.ArgumentList.Add(argument);
      using Process process = Process.Start(startInfo)!;
      string stdout = await process.StandardOutput.ReadToEndAsync();
      string stderr = await process.StandardError.ReadToEndAsync();
      await process.WaitForExitAsync();
      Assert.True(process.ExitCode == 0, $"Timestamp conversion harness failed: {stderr}{Environment.NewLine}{stdout}");
    }
    finally
    {
      if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
  }

  [Theory]
  [InlineData("eng/run-deployment.ps1", "function Get-CurrentInstalledRelease")]
  [InlineData("src/TreadmillRunner.Gateway/Updates/update-helper.ps1", "function Assert-ExactPath")]
  public async Task Deployment_helpers_accept_the_unquoted_service_executable_path_returned_by_CIM(
    string relativeScriptPath,
    string nextFunction)
  {
    string source = File.ReadAllText(Path.Combine(ProjectRoot, relativeScriptPath));
    int functionStart = source.IndexOf("function Get-ServiceExecutablePath", StringComparison.Ordinal);
    int functionEnd = source.IndexOf(nextFunction, functionStart, StringComparison.Ordinal);
    Assert.True(functionStart >= 0 && functionEnd > functionStart);
    string function = source[functionStart..functionEnd];
    string root = Path.Combine(Path.GetTempPath(), "TreadmillRunner.DeploymentContract", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    string scriptPath = Path.Combine(root, "service-image-path.ps1");
    string testScript = function + """

$expected = 'C:\Program Files\TreadmillRunner\releases\1.5.76\TreadmillRunner.Gateway.exe'
if ((Get-ServiceExecutablePath -ImagePath $expected) -cne $expected) {
  throw 'The unquoted CIM service path was not preserved.'
}
if ((Get-ServiceExecutablePath -ImagePath ('"' + $expected + '"')) -cne $expected) {
  throw 'The quoted service path was not unwrapped.'
}
$rejected = $false
try {
  Get-ServiceExecutablePath -ImagePath ($expected + ' --unexpected') | Out-Null
}
catch {
  if ($_.Exception.Message -notlike '*not a single executable path*') { throw }
  $rejected = $true
}
if (-not $rejected) { throw 'Service arguments were accepted as an executable path.' }
$normalizingSuffixRejected = $false
try {
  Get-ServiceExecutablePath -ImagePath ($expected + ' ignored\..\TreadmillRunner.Gateway.exe') | Out-Null
}
catch {
  if ($_.Exception.Message -notlike '*not a canonical executable path*') { throw }
  $normalizingSuffixRejected = $true
}
if (-not $normalizingSuffixRejected) { throw 'A normalizing service argument suffix was accepted.' }
""";
    await File.WriteAllTextAsync(scriptPath, testScript);
    try
    {
      var startInfo = new ProcessStartInfo
      {
        FileName = "powershell.exe",
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardError = true,
        RedirectStandardOutput = true,
      };
      foreach (string argument in new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", scriptPath })
        startInfo.ArgumentList.Add(argument);
      using Process process = Process.Start(startInfo)!;
      string output = await process.StandardOutput.ReadToEndAsync();
      string error = await process.StandardError.ReadToEndAsync();
      await process.WaitForExitAsync();
      Assert.True(process.ExitCode == 0, $"Deployment service-path harness failed: {error}{Environment.NewLine}{output}");
    }
    finally
    {
      if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
  }

  [Fact]
  public void Deployment_coordinator_requires_exact_release_commit_and_explicit_idle_activation()
  {
    string script = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "run-deployment.ps1"));
    Assert.Contains("ExpectedVersion", script, StringComparison.Ordinal);
    Assert.Contains("ExpectedCommit", script, StringComparison.Ordinal);
    Assert.Contains("ExpectedRelease", script, StringComparison.Ordinal);
    Assert.Contains("Invoke-GhJson", script, StringComparison.Ordinal);
    Assert.Contains("'release', 'view'", script, StringComparison.Ordinal);
    Assert.Contains("gh api", script, StringComparison.Ordinal);
    Assert.Contains("SHA256SUMS.txt", script, StringComparison.Ordinal);
    Assert.Contains("install-stable-update-feed.ps1", script, StringComparison.Ordinal);
    Assert.Contains("physical-acceptance-preflight.ps1", script, StringComparison.Ordinal);
    Assert.Contains("/api/updates/check", script, StringComparison.Ordinal);
    Assert.Contains("/api/updates/stage", script, StringComparison.Ordinal);
    Assert.Contains("/api/updates/activate", script, StringComparison.Ordinal);
    Assert.Contains("Confirmation ACTIVATE", script, StringComparison.Ordinal);
    Assert.Contains("StatusCode -eq 204", script, StringComparison.Ordinal);
    Assert.Contains("StatusCode -ne 200", script, StringComparison.Ordinal);
    Assert.Contains("$text -eq '4'", script, StringComparison.Ordinal);
    Assert.Contains("$text -eq '5'", script, StringComparison.Ordinal);
    Assert.Contains("$text -eq '6'", script, StringComparison.Ordinal);
    Assert.Contains("$text -eq '7'", script, StringComparison.Ordinal);
    Assert.Contains("$text -eq 'Interrupted'", script, StringComparison.Ordinal);
    Assert.Contains("$text -eq 'Faulted'", script, StringComparison.Ordinal);
    Assert.Contains("Convert-TerminalSessionState -Value $history.state", script, StringComparison.Ordinal);
    Assert.Contains("Restart-Service -Name 'TreadmillRunnerGateway'", script, StringComparison.Ordinal);
    Assert.Contains("/api/history/$sessionId", script, StringComparison.Ordinal);
    Assert.Contains("The live session $sessionId and durable history disagree", script, StringComparison.Ordinal);
    Assert.Contains("/api/system/version", script, StringComparison.Ordinal);
    Assert.Contains("/api/planning/profiles", script, StringComparison.Ordinal);
    Assert.Contains("/api/history?profileId=", script, StringComparison.Ordinal);
    Assert.Contains("take=5000", script, StringComparison.Ordinal);
    Assert.Contains("Expand-JsonArray", script, StringComparison.Ordinal);
    Assert.Contains("Profile $($profile.id) payload changed", script, StringComparison.Ordinal);
    Assert.Contains("History item $historyId", script, StringComparison.Ordinal);
    Assert.Contains("$historyId = [string]$historyItem.sessionId", script, StringComparison.Ordinal);
    Assert.DoesNotContain("$historyId = [string]$historyItem.id", script, StringComparison.Ordinal);
    Assert.Contains("stagedVersion -ne $ExpectedVersion", script, StringComparison.Ordinal);
    Assert.Contains("schemaVersion -ne 1", script, StringComparison.Ordinal);
    Assert.Contains("manifest.channel -cne 'stable'", script, StringComparison.Ordinal);
    Assert.Contains("Get-CurrentInstalledRelease", script, StringComparison.Ordinal);
    Assert.Contains("function Convert-ToUtcDateTimeOffset", script, StringComparison.Ordinal);
    Assert.Contains("has no timezone information", script, StringComparison.Ordinal);
    Assert.Contains("zoned ISO-8601 timestamp", script, StringComparison.Ordinal);
    Assert.Contains("Convert-ToUtcDateTimeOffset -Value $status.lastCheckedAtUtc", script, StringComparison.Ordinal);
    Assert.Contains("$statusCheckedAtUtc -ge $ActivationStartedAtUtc.AddSeconds(-2)", script, StringComparison.Ordinal);
    Assert.Contains("Convert-ToUtcDateTimeOffset -Value $serviceProcess.StartTime", script, StringComparison.Ordinal);
    Assert.Contains("function Get-ActivationFailureEvidence", script, StringComparison.Ordinal);
    Assert.Contains("$status.availableVersion -ceq $ExpectedVersion", script, StringComparison.Ordinal);
    Assert.Contains("$occurredAtUtc -lt $ActivationStartedAtUtc.AddSeconds(-2)", script, StringComparison.Ordinal);
    Assert.Contains("Activation failed for $ExpectedVersion with terminal state", script, StringComparison.Ordinal);
    Assert.Contains("Expand-VerifiedRepairSource", script, StringComparison.Ordinal);
    Assert.Contains("Repair-ProtectedInfrastructure", script, StringComparison.Ordinal);
    Assert.Contains("protected-infrastructure-repair", script, StringComparison.Ordinal);
    Assert.Contains("[switch] $ForceDownload", script, StringComparison.Ordinal);
    Assert.Contains("artifacts\\releases\\$ExpectedVersion", script, StringComparison.Ordinal);
    Assert.Contains("if (-not $usedLocalAssets)", script, StringComparison.Ordinal);
    Assert.Contains("gh release download", script, StringComparison.Ordinal);
    Assert.Contains("every checksum remain authoritative", script, StringComparison.Ordinal);
    Assert.Contains("$protectedInfrastructureCurrent", script, StringComparison.Ordinal);
    Assert.Contains("(Get-Sha256Hex -Path $protectedHelper) -ceq $helperHash", script, StringComparison.Ordinal);
    Assert.Contains("skipping service repair", script, StringComparison.Ordinal);
    Assert.Contains("-RepairUpdateInfrastructureOnly", script, StringComparison.Ordinal);
    Assert.Contains("Invoke-PendingActivationReconciliation", script, StringComparison.Ordinal);
    Assert.Contains("Invoke-StaleActivatingCoordinatorNormalization", script, StringComparison.Ordinal);
    Assert.Contains("schtasks.exe /Run /TN '\\TreadmillRunnerUpdate'", script, StringComparison.Ordinal);
    Assert.Contains("Global\\TreadmillRunnerGateway.Maintenance", script, StringComparison.Ordinal);
    Assert.Contains("$journal.state -cne 'RolledBack'", script, StringComparison.Ordinal);
    Assert.Contains("$task.Settings.MultipleInstances -ine 'IgnoreNew'", script, StringComparison.Ordinal);
    Assert.Contains("$dispatchIdentity -cne $planIdentity", script, StringComparison.Ordinal);
    Assert.Contains("(Get-Sha256Hex -Path $journalPath) -cne $journalHash", script, StringComparison.Ordinal);
    Assert.Contains("$dispatchObserved", script, StringComparison.Ordinal);
    Assert.Contains("The pending activation transaction journal changed after reconciliation", script, StringComparison.Ordinal);
    Assert.Contains("The pending activation inbox is not a regular protected file", script, StringComparison.Ordinal);
    Assert.Contains("$status.state -cne 'Activating'", script, StringComparison.Ordinal);
    Assert.Contains("$staleStatusVersion = [string]$status.availableVersion", script, StringComparison.Ordinal);
    Assert.Contains("$liveBeforeRestart.StatusCode -ne 204", script, StringComparison.Ordinal);
    Assert.Contains("$task.State -cne 'Ready'", script, StringComparison.Ordinal);
    Assert.Contains("$taskResult = [uint32]$taskInfo.LastTaskResult", script, StringComparison.Ordinal);
    Assert.Contains("$taskResult -ne 0", script, StringComparison.Ordinal);
    Assert.Contains("The failed protected update task invocation does not match the exact terminal rollback journal", script, StringComparison.Ordinal);
    Assert.Contains("/api/operations/database/status", script, StringComparison.Ordinal);
    Assert.Contains("HealthyWithBackupWarning", script, StringComparison.Ordinal);
    Assert.Contains("$databaseIdentityRecheck -cne $databaseIdentity", script, StringComparison.Ordinal);
    Assert.Contains("$serviceStartedAtUtc = Convert-ToUtcDateTimeOffset -Value $serviceProcess.StartTime", script, StringComparison.Ordinal);
    Assert.Contains("$serviceStartedAtUtc -ge $journalOccurredAtUtc", script, StringComparison.Ordinal);
    Assert.Contains("Restart-Service -Name 'TreadmillRunnerGateway' -Force", script, StringComparison.Ordinal);
    Assert.Contains("$afterStatus.state -ceq 'Activating'", script, StringComparison.Ordinal);
    Assert.Contains("$afterStatus.currentVersion -cne $ExpectedCurrentVersion", script, StringComparison.Ordinal);
    Assert.Contains("$afterTask.State -cne 'Ready'", script, StringComparison.Ordinal);
    Assert.Contains("$afterTask.Settings.MultipleInstances -ine 'IgnoreNew'", script, StringComparison.Ordinal);
    Assert.Contains("$afterTaskInfo.LastTaskResult -ne $taskResult", script, StringComparison.Ordinal);
    Assert.Contains("$afterService.StartMode -ne 'Auto'", script, StringComparison.Ordinal);
    Assert.Contains("The exact terminal RolledBack journal changed during stale coordinator normalization", script, StringComparison.Ordinal);
    Assert.Contains("if ((Test-Path -LiteralPath $pendingPlanPath) -or (Test-Path -LiteralPath $maintenanceMarkerPath))", script, StringComparison.Ordinal);
    Assert.Contains("The gateway did not return to readiness and HTTP 204 idle state", script, StringComparison.Ordinal);
    int reconciliationStart = script.IndexOf("function Invoke-PendingActivationReconciliation", StringComparison.Ordinal);
    int mutexWait = script.IndexOf("$maintenanceMutex.WaitOne", reconciliationStart, StringComparison.Ordinal);
    int noPlanReturn = script.IndexOf("if (-not (Test-Path -LiteralPath $pendingPlanPath)) { return }", reconciliationStart, StringComparison.Ordinal);
    Assert.True(reconciliationStart >= 0 && mutexWait >= 0 && noPlanReturn > mutexWait,
      "The no-plan decision must be established only after the maintenance mutex is acquired.");
    int repair = script.LastIndexOf("Repair-ProtectedInfrastructure", StringComparison.Ordinal);
    int reconcile = script.LastIndexOf("Invoke-PendingActivationReconciliation", StringComparison.Ordinal);
    int normalize = script.LastIndexOf("Invoke-StaleActivatingCoordinatorNormalization", StringComparison.Ordinal);
    int feed = script.IndexOf("install-stable-update-feed.ps1", StringComparison.Ordinal);
    Assert.True(repair >= 0 && reconcile > repair && normalize > reconcile && feed > normalize,
      "protected infrastructure repair, pending-plan reconciliation, and stale coordinator normalization must precede feed publication");
    Assert.Contains("four installer-required entries", script, StringComparison.Ordinal);
    Assert.Contains("if (-not $DryRun)", script, StringComparison.Ordinal);
    Assert.Contains("Normalize a verified terminal session before the GET-only physical", script, StringComparison.Ordinal);
    int preflight = script.IndexOf("# This is a GET-only, no-command preflight", StringComparison.Ordinal);
    int preflightIdle = script.IndexOf("Normalize a verified terminal session before the GET-only physical", StringComparison.Ordinal);
    Assert.True(preflightIdle >= 0 && preflight > preflightIdle,
      "mutating deployment modes must normalize a terminal session before physical preflight");
  }

  [Fact]
  public void Update_manager_retention_is_terminal_state_only_and_conservative()
  {
    string manager = File.ReadAllText(Path.Combine(ProjectRoot, "src", "TreadmillRunner.Gateway", "Updates", "UpdateManager.cs"));
    string endpoints = File.ReadAllText(Path.Combine(ProjectRoot, "src", "TreadmillRunner.Gateway", "Updates", "UpdateEndpoints.cs"));
    Assert.Contains("MaximumRetainedTerminalTransactions = 5", manager, StringComparison.Ordinal);
    Assert.Contains("journal.State is \"Activated\" or \"RolledBack\"", manager, StringComparison.Ordinal);
    Assert.Contains("journal.State is not (\"Activating\" or \"Activated\" or \"RolledBack\" or \"RollbackFailed\")", manager, StringComparison.Ordinal);
    Assert.Contains("pending-activation.json", manager, StringComparison.Ordinal);
    Assert.Contains("ScheduledTaskName must be TreadmillRunnerUpdate", manager, StringComparison.Ordinal);
    Assert.Contains("ContainsReparsePoint", manager, StringComparison.Ordinal);
    Assert.Contains("Staged is { } staged", manager, StringComparison.Ordinal);
    Assert.Contains("Directory.Delete(stagePath, recursive: true)", manager, StringComparison.Ordinal);
    Assert.Contains("bool taskStarted = false", manager, StringComparison.Ordinal);
    Assert.Contains("catch (Exception) when (taskStarted)", manager, StringComparison.Ordinal);
    Assert.Contains("launcher result was indeterminate", manager, StringComparison.Ordinal);
    Assert.Contains("Task.Run", manager, StringComparison.Ordinal);
    Assert.Contains("ActivateUnderMaintenanceMutex", manager, StringComparison.Ordinal);
    Assert.Contains("using MaintenanceMutexLease maintenanceLease = AcquireMaintenanceMutex()", manager, StringComparison.Ordinal);
    Assert.Contains("EnsureReleaseWasNotRejected(staged.Version)", manager, StringComparison.Ordinal);
    Assert.Contains("ReadTransactionJournalsForActivation", manager, StringComparison.Ordinal);
    Assert.Contains("Update transaction history is unreadable or ambiguous", manager, StringComparison.Ordinal);
    Assert.Contains("The update maintenance lock could not be acquired", manager, StringComparison.Ordinal);
    Assert.Contains("The signed update task was queued", manager, StringComparison.Ordinal);
    Assert.Contains("if (!activationAccepted) await live.CancelMaintenanceAsync", endpoints, StringComparison.Ordinal);
  }

  [Fact]
  [Trait("Category", "ReleaseSmoke")]
  public void Release_retention_is_terminal_only_and_fails_closed_on_ambiguous_paths()
  {
    string helper = File.ReadAllText(Path.Combine(ProjectRoot, "src", "TreadmillRunner.Gateway", "Updates", "update-helper.ps1"));
    string installer = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "install-gateway-service.ps1"));

    foreach (string script in new[] { helper, installer })
    {
      Assert.Contains("Remove-Superseded", script, StringComparison.Ordinal);
      Assert.Contains("ReparsePoint", script, StringComparison.Ordinal);
      Assert.Contains("non-version artifact", script, StringComparison.Ordinal);
      Assert.Contains("TreadmillRunner.Gateway.exe", script, StringComparison.Ordinal);
      Assert.Contains("current service release", script, StringComparison.OrdinalIgnoreCase);
      Assert.Contains("current service release as superseded", script, StringComparison.OrdinalIgnoreCase);
    }

    int helperActivation = helper.IndexOf(
      "Write-JournalPayload -Path $JournalPath -TransactionId $TransactionId -Version $ExpectedVersion -State 'Activated'",
      StringComparison.Ordinal);
    int helperCompletion = helper.IndexOf("Complete-ActivatedParentCleanup", helperActivation, StringComparison.Ordinal);
    int helperCleanupFunction = helper.IndexOf("function Complete-ActivatedParentCleanup", StringComparison.Ordinal);
    int helperRetention = helper.IndexOf("Remove-SupersededReleases -InstallRoot", StringComparison.Ordinal);
    Assert.True(helperActivation >= 0 && helperCompletion > helperActivation &&
      helperCleanupFunction >= 0 && helperRetention > helperCleanupFunction,
      "Protected updater retention must be reachable only after the authoritative Activated journal write.");

    int installerCommit = installer.LastIndexOf("Write-InstallerState -Phase 'Committed'", StringComparison.Ordinal);
    int migrationCommit = installer.LastIndexOf("Commit-InstallerMigrationBackup", StringComparison.Ordinal);
    int postCommit = installer.LastIndexOf("Set-PostCommitOperationalInfrastructure", StringComparison.Ordinal);
    int installerRetention = installer.LastIndexOf("Remove-SupersededInstallerReleases", StringComparison.Ordinal);
    Assert.True(installerCommit >= 0 && migrationCommit > installerCommit && postCommit > migrationCommit &&
      installerRetention > postCommit,
      "Installer retention must run only after the durable commit and post-commit infrastructure succeed.");
  }

  [Fact]
  [Trait("Category", "ReleaseSmoke")]
  public void Service_installer_supports_in_place_update_infrastructure_hardening()
  {
    string script = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "install-gateway-service.ps1"));

    Assert.Contains("RepairUpdateInfrastructureOnly", script, StringComparison.Ordinal);
    Assert.Contains("$taskName, $guardianTaskName", script, StringComparison.Ordinal);
    Assert.Contains("$updaterRoot 'signing.cer'", script, StringComparison.Ordinal);
    Assert.Contains("$readOnlyDirectory", script, StringComparison.Ordinal);
    Assert.Contains("$writableDirectory", script, StringComparison.Ordinal);
    Assert.Contains("-InstallRoot", script, StringComparison.Ordinal);
    Assert.Contains("-DataRoot", script, StringComparison.Ordinal);
    Assert.Contains("$dataProtectionKeyPath = Join-Path $resolvedDataRoot 'data\\keys'", script, StringComparison.Ordinal);
    Assert.Contains("Persistence__DataProtectionKeyPath=$dataProtectionKeyPath", script, StringComparison.Ordinal);
    Assert.Contains("$dataProtectionKeyPath, $backupRoot", script, StringComparison.Ordinal);
    Assert.Contains("Updates\\service-guardian.ps1", script, StringComparison.Ordinal);
    Assert.Contains("TreadmillRunnerGuardian", script, StringComparison.Ordinal);
    Assert.Contains("service-maintenance.lock", script, StringComparison.Ordinal);
    Assert.Contains("Test-RepairPendingActivation", script, StringComparison.Ordinal);
    Assert.Contains("terminal RolledBack", script, StringComparison.Ordinal);
    Assert.Contains("Repair mode cannot proceed while update maintenance is active", script, StringComparison.Ordinal);
    Assert.Contains("journal.transactionId -cne $transactionId", script, StringComparison.Ordinal);
    Assert.Contains("journal.version -cne $version", script, StringComparison.Ordinal);
    Assert.Contains("[string]$journal.state -cne 'RolledBack'", script, StringComparison.Ordinal);
    Assert.Contains("failureflag $serviceName 1", script, StringComparison.Ordinal);
    Assert.Contains("pending activation or refresh workspace", script, StringComparison.Ordinal);
    Assert.Contains("Global\\TreadmillRunnerGateway.Maintenance", script, StringComparison.Ordinal);
    int maintenanceInitialization = script.IndexOf("$maintenanceMutexHeld = $false", StringComparison.Ordinal);
    int maintenanceAcquisition = script.IndexOf("$maintenanceMutex = [System.Threading.Mutex]::new", StringComparison.Ordinal);
    Assert.True(maintenanceInitialization >= 0 && maintenanceInitialization < maintenanceAcquisition,
      "Installer cleanup state must be initialized before mutex construction can fail.");
    Assert.Contains("if ($maintenanceMutexHeld -and $null -ne $maintenanceMutex)", script, StringComparison.Ordinal);
    Assert.Contains("if ([string]$state.phase -eq 'Committed')", script, StringComparison.Ordinal);
    Assert.Contains("processStartTimeUtc", script, StringComparison.Ordinal);
    Assert.Contains("processPath", script, StringComparison.Ordinal);
    Assert.Contains("Get-ExistingGatewayService", script, StringComparison.Ordinal);
    Assert.Contains("Get-ExistingRootScheduledTask", script, StringComparison.Ordinal);
    Assert.Contains("does not own the existing gateway service image", script, StringComparison.Ordinal);
    Assert.Contains("protectedFiles", script, StringComparison.Ordinal);
    Assert.Contains("serviceEnvironmentCaptured", script, StringComparison.Ordinal);
    Assert.Contains("directoryAclStates", script, StringComparison.Ordinal);
    Assert.Contains("Restore-InstallerMutableInfrastructure", script, StringComparison.Ordinal);
    Assert.Contains("Set-PostCommitOperationalInfrastructure", script, StringComparison.Ordinal);
    Assert.Contains("backupSha256", script, StringComparison.Ordinal);
    Assert.Contains("Initialize-InstallerProtectedFileState", script, StringComparison.Ordinal);
    Assert.Contains("record.changed", script, StringComparison.Ordinal);
    Assert.Contains("migrationBackupPath", script, StringComparison.Ordinal);
    Assert.Contains("migrationBackupSha256", script, StringComparison.Ordinal);
    Assert.Contains("restoredMigrationPhases", script, StringComparison.Ordinal);
    Assert.Contains("migration backup is missing and the database restore is not durably verified", script, StringComparison.Ordinal);
    Assert.Contains("MigrationCommitted", script, StringComparison.Ordinal);
    Assert.Contains("Commit-InstallerMigrationBackup", script, StringComparison.Ordinal);
    int durableCommit = script.LastIndexOf("Write-InstallerState -Phase 'Committed'", StringComparison.Ordinal);
    int migrationSnapshotCleanup = script.LastIndexOf("Commit-InstallerMigrationBackup", StringComparison.Ordinal);
    Assert.True(durableCommit >= 0 && migrationSnapshotCleanup > durableCommit);
    Assert.Contains("Register-ScheduledTask -TaskName $Name -Xml $PreviousXml", script, StringComparison.Ordinal);
    Assert.Contains("Unregister-ScheduledTask -TaskName $Name", script, StringComparison.Ordinal);
    Assert.Contains("updateTaskRegistrationCompleted", script, StringComparison.Ordinal);
    Assert.Contains("guardianTaskRegistrationCompleted", script, StringComparison.Ordinal);
    Assert.Contains("updateTaskRegisteredArguments", script, StringComparison.Ordinal);
    Assert.Contains("guardianTaskRegisteredArguments", script, StringComparison.Ordinal);
    Assert.Contains("Test-InstallerTaskMatchesRegistration", script, StringComparison.Ordinal);
    Assert.Contains("is neither the prior task nor the exact transaction registration", script, StringComparison.Ordinal);
    Assert.Contains("Recovery is idempotent after the compensating mutation itself completed", script, StringComparison.Ordinal);
    Assert.Contains("$RegistrationCompleted -and", script, StringComparison.Ordinal);
    Assert.Contains("Restore-InstallerServiceImageSafely", script, StringComparison.Ordinal);
    Assert.Contains("current gateway service image changed outside this installer transaction", script, StringComparison.Ordinal);
    Assert.Contains("FileOptions]::WriteThrough", script, StringComparison.Ordinal);
    Assert.Contains("function Get-InstallerSwapPaths", script, StringComparison.Ordinal);
    Assert.Contains("function Publish-DurableFile", script, StringComparison.Ordinal);
    Assert.Contains(".installer-$TransactionId-swap-backup-$leaf.tmp", script, StringComparison.Ordinal);
    Assert.Contains("$markerStateSwapPaths = Get-InstallerSwapPaths", script, StringComparison.Ordinal);
    Assert.Contains("[System.IO.File]::Move($markerStateSwapPaths.Backup, $markerStateSwapPaths.Destination)", script, StringComparison.Ordinal);
    Assert.DoesNotContain("[System.IO.File]::Replace($temporary, $Destination, $null, $true)", script, StringComparison.Ordinal);
    Assert.DoesNotContain("[System.IO.File]::Replace($temporary, $installerStatePath, $null, $true)", script, StringComparison.Ordinal);
    Assert.Contains("The installer maintenance marker is no longer owned by this transaction", script, StringComparison.Ordinal);
    int serviceMutationRecord = script.IndexOf("Write-InstallerState -Phase 'ServiceMutationStarted'", StringComparison.Ordinal);
    int serviceStop = script.IndexOf("Stop-Service -Name $serviceName -Force", serviceMutationRecord, StringComparison.Ordinal);
    Assert.True(serviceMutationRecord >= 0 && serviceStop > serviceMutationRecord);
  }

  [Fact]
  public void Service_guardian_recovers_only_outside_maintenance_and_bounds_its_log()
  {
    string script = File.ReadAllText(Path.Combine(ProjectRoot, "src", "TreadmillRunner.Gateway", "Updates", "service-guardian.ps1"));

    Assert.Contains("service-maintenance.lock", script, StringComparison.Ordinal);
    Assert.Contains("$maximumLogBytes = 1MB", script, StringComparison.Ordinal);
    Assert.Contains("service-guardian.previous.log", script, StringComparison.Ordinal);
    Assert.Contains("service-guardian-state.json", script, StringComparison.Ordinal);
    Assert.Contains("Microsoft-Windows-Services/Diagnostic", script, StringComparison.Ordinal);
    Assert.Contains("clientProcessId", script, StringComparison.Ordinal);
    Assert.Contains("parentProcessId", script, StringComparison.Ordinal);
    Assert.Contains("controlCode", script, StringComparison.Ordinal);
    Assert.Contains("Get-WinEvent", script, StringComparison.Ordinal);
    Assert.DoesNotContain("CommandLine", script, StringComparison.Ordinal);
    Assert.Contains("Start-Service -Name $ServiceName", script, StringComparison.Ordinal);
    Assert.Contains("recovery-complete", script, StringComparison.Ordinal);
    Assert.Contains("Global\\TreadmillRunnerGateway.Maintenance", script, StringComparison.Ordinal);
    Assert.Contains("Wait-MaintenanceMutex", script, StringComparison.Ordinal);
    Assert.Contains("AbandonedMutexException", script, StringComparison.Ordinal);
    Assert.DoesNotContain("Stop-Service", script, StringComparison.Ordinal);

    const string markerCheck = "Test-Path -LiteralPath $maintenanceMarker -PathType Leaf";
    int stoppedServiceCheck = script.IndexOf("if ($service.State -ne 'Stopped')", StringComparison.Ordinal);
    int secondMarkerCheck = script.IndexOf(markerCheck, stoppedServiceCheck, StringComparison.Ordinal);
    int thirdMarkerCheck = script.IndexOf(markerCheck, secondMarkerCheck + markerCheck.Length, StringComparison.Ordinal);
    int recoveryStart = script.IndexOf("Write-GuardianLog -EventName 'recovery-start'", StringComparison.Ordinal);
    Assert.True(stoppedServiceCheck >= 0 && secondMarkerCheck > stoppedServiceCheck);
    Assert.True(thirdMarkerCheck > secondMarkerCheck && thirdMarkerCheck < recoveryStart);
  }

  [Fact]
  public void Service_installer_enables_a_bounded_service_control_diagnostic_channel()
  {
    string script = File.ReadAllText(Path.Combine(ProjectRoot, "eng", "install-gateway-service.ps1"));

    Assert.Contains("Microsoft-Windows-Services/Diagnostic", script, StringComparison.Ordinal);
    Assert.Contains("wevtutil.exe sl $serviceDiagnosticLog /ms:4194304 /q:true", script, StringComparison.Ordinal);
    Assert.Contains("wevtutil.exe sl $serviceDiagnosticLog /e:true /q:true", script, StringComparison.Ordinal);
  }

  [Fact]
  public async Task Service_guardian_honors_the_maintenance_marker_under_Windows_PowerShell_5_1()
  {
    string root = Path.Combine(Path.GetTempPath(), "TreadmillRunner.GuardianTests", Guid.NewGuid().ToString("N"));
    string updates = Path.Combine(root, "updates");
    Directory.CreateDirectory(updates);
    await File.WriteAllTextAsync(Path.Combine(updates, "service-maintenance.lock"), "test");
    try
    {
      var startInfo = new ProcessStartInfo
      {
        FileName = "powershell.exe",
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardError = true,
        RedirectStandardOutput = true,
      };
      foreach (string argument in new[]
      {
        "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File",
        Path.Combine(ProjectRoot, "src", "TreadmillRunner.Gateway", "Updates", "service-guardian.ps1"),
        "-ServiceName", "TreadmillRunnerMissingTestService",
        "-DataRoot", root,
      }) startInfo.ArgumentList.Add(argument);
      using Process process = Process.Start(startInfo)!;
      string output = await process.StandardOutput.ReadToEndAsync();
      string error = await process.StandardError.ReadToEndAsync();
      await process.WaitForExitAsync();
      Assert.True(process.ExitCode == 0, $"Guardian did not honor maintenance: {error}{Environment.NewLine}{output}");
      Assert.False(File.Exists(Path.Combine(root, "logs", "service-guardian.log")));
    }
    finally
    {
      if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
  }

  private static string FindProjectRoot()
  {
    DirectoryInfo? current = new(AppContext.BaseDirectory);
    while (current is not null)
    {
      if (File.Exists(Path.Combine(current.FullName, "TreadmillRunner.slnx"))) return current.FullName;
      current = current.Parent;
    }

    throw new InvalidOperationException("The TreadmillRunner project root could not be found.");
  }
}
