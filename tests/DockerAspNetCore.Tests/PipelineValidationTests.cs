using System.IO;
using Xunit;

namespace DockerAspNetCore.Tests;

public class PipelineValidationTests
{
    private static string GetRepoRoot()
    {
        var currentDir = Directory.GetCurrentDirectory();
        var dirInfo = new DirectoryInfo(currentDir);

        while (dirInfo != null && !File.Exists(Path.Combine(dirInfo.FullName, "DockerAspNetCore.slnx")))
        {
            dirInfo = dirInfo.Parent;
        }

        Assert.NotNull(dirInfo);
        return dirInfo.FullName;
    }

    [Fact]
    public void Jenkinsfile_ExistsInJenkinsDirectory()
    {
        var repoRoot = GetRepoRoot();
        var jenkinsfilePath = Path.Combine(repoRoot, "jenkins", "Jenkinsfile");

        Assert.True(File.Exists(jenkinsfilePath), $"Jenkinsfile should exist at {jenkinsfilePath}");
    }

    [Fact]
    public void Jenkinsfile_ContainsRequiredPipelineStages()
    {
        var repoRoot = GetRepoRoot();
        var jenkinsfilePath = Path.Combine(repoRoot, "jenkins", "Jenkinsfile");
        var content = File.ReadAllText(jenkinsfilePath);

        Assert.Contains("stage('Checkout')", content);
        Assert.Contains("stage('Restore & Build')", content);
        Assert.Contains("stage('Test')", content);
        Assert.Contains("stage('Docker Build & Scan')", content);
        Assert.Contains("stage('Push to Registry')", content);
        Assert.Contains("stage('Deploy to Kubernetes')", content);
    }

    [Fact]
    public void Jenkinsfile_ReferencesSolutionAndTestProjectCorrectly()
    {
        var repoRoot = GetRepoRoot();
        var jenkinsfilePath = Path.Combine(repoRoot, "jenkins", "Jenkinsfile");
        var content = File.ReadAllText(jenkinsfilePath);

        Assert.Contains("DockerAspNetCore.slnx", content);
        Assert.Contains("tests/DockerAspNetCore.Tests/DockerAspNetCore.Tests.csproj", content);
        Assert.Contains("docker/Dockerfile", content);
    }

    [Fact]
    public void Jenkinsfile_UsesCredentialBindingsWithoutHardcodedSecrets()
    {
        var repoRoot = GetRepoRoot();
        var jenkinsfilePath = Path.Combine(repoRoot, "jenkins", "Jenkinsfile");
        var content = File.ReadAllText(jenkinsfilePath);

        Assert.Contains("credentials('docker-hub-credentials')", content);
        Assert.Contains("credentials('kubeconfig-file')", content);
        Assert.DoesNotContain("password =", content.ToLowerInvariant());
        Assert.DoesNotContain("password:", content.ToLowerInvariant());
    }
}
