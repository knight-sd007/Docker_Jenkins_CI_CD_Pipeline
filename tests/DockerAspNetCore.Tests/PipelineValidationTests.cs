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
    public void Jenkinsfile_RequiresTrustedAgentLabel()
    {
        var repoRoot = GetRepoRoot();
        var jenkinsfilePath = Path.Combine(repoRoot, "jenkins", "Jenkinsfile");
        var content = File.ReadAllText(jenkinsfilePath);

        Assert.Contains("label 'trusted-docker-k8s'", content);
        Assert.DoesNotContain("agent any", content);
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

    [Fact]
    public void GitHubActionsWorkflow_GeneratesKubernetesSecretsDynamicallyWithoutUnresolvedPlaceholders()
    {
        var repoRoot = GetRepoRoot();
        var workflowPath = Path.Combine(repoRoot, ".github", "workflows", "ci-cd.yml");
        var content = File.ReadAllText(workflowPath);

        Assert.Contains("kubectl create secret generic aspnetcore-api-secret", content);
        Assert.DoesNotContain("kubectl apply -f k8s/secret.yaml", content);
    }

    [Fact]
    public void GitHubActionsWorkflow_UsesImmutableImageTagForDeployment()
    {
        var repoRoot = GetRepoRoot();
        var workflowPath = Path.Combine(repoRoot, ".github", "workflows", "ci-cd.yml");
        var content = File.ReadAllText(workflowPath);

        Assert.Contains("IMAGE_TAG=\"${{ github.sha }}\"", content);
        Assert.Contains("sed \"s|\\${DOCKER_REGISTRY}/aspnetcore-api:latest|$IMAGE_FULL|g\" k8s/deployment.yaml", content);
    }

    [Fact]
    public void AppSettings_DefaultsToProductionEnvironment()
    {
        var repoRoot = GetRepoRoot();
        var appsettingsPath = Path.Combine(repoRoot, "src", "DockerAspNetCore", "appsettings.json");
        var content = File.ReadAllText(appsettingsPath);

        Assert.Contains("\"Environment\": \"Production\"", content);
    }

    [Fact]
    public void KubernetesSecret_TemplateContainsHeaderAndNoHardcodedCredentials()
    {
        var repoRoot = GetRepoRoot();
        var secretPath = Path.Combine(repoRoot, "k8s", "secret.yaml");
        var content = File.ReadAllText(secretPath);

        Assert.Contains("DO NOT APPLY DIRECTLY", content);
        Assert.DoesNotContain("Password123!", content);
        Assert.DoesNotContain("super-secret", content);
    }
}
