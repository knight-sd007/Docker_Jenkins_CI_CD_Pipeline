# 🚀 ASP.NET Core CI/CD Pipeline — DevOps Portfolio

A production-grade CI/CD pipeline for an ASP.NET Core 10.0 Web API, demonstrating Docker containerization, Jenkins automation, Kubernetes orchestration, and GitHub Actions workflows.

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat&logo=dotnet)](https://dotnet.microsoft.com/)
[![Docker](https://img.shields.io/badge/Docker-24.0-2496ED?style=flat&logo=docker)](https://www.docker.com/)
[![Jenkins](https://img.shields.io/badge/Jenkins-2.4-D24939?style=flat&logo=jenkins)](https://www.jenkins.io/)
[![Kubernetes](https://img.shields.io/badge/Kubernetes-1.29-326CE5?style=flat&logo=kubernetes)](https://kubernetes.io/)
[![GitHub Actions](https://img.shields.io/badge/GitHub_Actions-CI/CD-2088FF?style=flat&logo=githubactions)](https://github.com/features/actions)

---

## Table of Contents

- [Architecture Overview](#-architecture-overview)
- [Project Structure](#-project-structure)
- [Quick Start](#-quick-start)
- [Local Development](#-local-development)
- [Docker Setup](#-docker-setup)
- [Jenkins Pipeline](#-jenkins-pipeline)
- [Kubernetes Deployment](#-kubernetes-deployment)
- [GitHub Actions CI/CD](#-github-actions-cicd)
- [Health Checks](#-health-checks)
- [Environment Variables](#-environment-variables)
- [Security Considerations](#-security-considerations)
- [Screenshots](#-screenshots)
- [FAQ](#-faq)
- [License](#-license)

---

## Architecture Overview

```
 ┌─────────────┐    ┌─────────────┐    ┌────────────────┐
 │  Developer  │    │   GitHub    │    │ GitHub Actions │
 │  (push)     │───▶│  (repo)     │───▶│ or Jenkins     │
 └─────────────┘    └─────────────┘    └───────┬────────┘
                                               │
                    Build / Test / Scan        │
                    Docker Build & Push        │
                                               │
                     ┌─────────────────────────┘
                     ▼
          ┌─────────────────────┐
          │  Container Registry │
          │  (Docker Hub / ECR) │
          └─────────┬───────────┘
                    │
                    ▼
          ┌─────────────────────┐
          │   Kubernetes (AKS)  │
          │  ┌───────────────┐  │
          │  │   Ingress     │  │
          │  └──────┬────────┘  │
          │  ┌──────▼────────┐  │
          │  │   Service      │  │
          │  └──────┬────────┘  │
          │  ┌──────▼────────┐  │
          │  │  Deployment    │  │
          │  │  (3 replicas)  │  │
          │  └───────────────┘  │
          └─────────────────────┘
```

### Pipeline Stages (Jenkins)

| Stage | Description |
|-------|-------------|
| **Checkout** | Clone source from Git, set build metadata |
| **Restore & Build** | `dotnet restore` + `dotnet build -c Release` |
| **Test** | `dotnet test` with TRX logger, publish results |
| **Docker Build & Scan** | Multi-stage Docker build + Trivy vulnerability scan |
| **Push to Registry** | Push tagged image to Docker Registry (main branch only) |
| **Deploy to K8s** | `kubectl set image` + `rollout status` (main branch only) |

---

## Project Structure

```
.
├── src/
│   └── DockerAspNetCore/                # ASP.NET Core 10.0 Web API
│       ├── Controllers/
│       │   ├── HealthController.cs      # Health check endpoints
│       │   └── WeatherForecastController.cs
│       ├── Properties/
│       │   └── launchSettings.json
│       ├── DockerAspNetCore.csproj
│       ├── Program.cs
│       └── appsettings.json
│
├── docker/
│   ├── Dockerfile                       # Multi-stage production image
│   └── .dockerignore                    # Build context exclusions
│
├── docker-compose/
│   ├── docker-compose.yml               # Production compose file
│   └── docker-compose.override.yml      # Development overrides
│
├── jenkins/
│   └── Jenkinsfile                      # Declarative Pipeline (7 stages)
│
├── k8s/
│   ├── deployment.yaml                  # 3-replica rolling update
│   ├── service.yaml                     # ClusterIP on port 80→5000
│   ├── configmap.yaml                   # Non-sensitive config
│   ├── secret.yaml                      # Sensitive values reference
│   ├── ingress.yaml                     # TLS + nginx ingress
│   └── hpa.yaml                         # CPU/Memory autoscaling
│
├── .github/
│   └── workflows/
│       └── ci-cd.yml                    # GitHub Actions alternative
│
├── .env.example                         # Environment variable template
├── .gitignore
└── README.md
```

---

## Quick Start

### Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) 24+
- [kubectl](https://kubernetes.io/docs/tasks/tools/) (optional, for K8s)
- [Jenkins](https://www.jenkins.io/download/) (optional, for Jenkins pipeline)

### Run Locally (No Docker)

```bash
# Clone the repository
git clone https://github.com/<your-username>/Docker_Jenkins_CI_CD_Pipeline.git
cd Docker_Jenkins_CI_CD_Pipeline

# Restore and run
dotnet restore src/DockerAspNetCore/DockerAspNetCore.csproj
dotnet run --project src/DockerAspNetCore/DockerAspNetCore.csproj

# Open http://localhost:5000/swagger
# Health: http://localhost:5000/health
```

### Run with Docker Compose

```bash
# Copy environment template
cp .env.example .env
# Edit .env with your values (or leave defaults for local)

# Build and start
docker compose -f docker-compose/docker-compose.yml up -d --build

# Check health
curl http://localhost:5000/health

# View logs
docker compose -f docker-compose/docker-compose.yml logs -f

# Stop
docker compose -f docker-compose/docker-compose.yml down
```

---

## Local Development

```bash
# Development mode with hot reload
docker compose \
  -f docker-compose/docker-compose.yml \
  -f docker-compose/docker-compose.override.yml \
  up -d --build

# The override mounts source as volume and sets ASPNETCORE_ENVIRONMENT=Development
```

**Development vs Production:**

| Feature | Development | Production |
|---------|-------------|------------|
| Swagger UI | Enabled | Disabled |
| Hot Reload | Source volumes | None |
| User | root (dev) | appuser (1001) |
| Health Check | Manual | Docker HEALTHCHECK |

---

## Docker Setup

### Dockerfile (Multi-Stage Build)

The image is built in two stages:

1. **Build Stage** (`mcr.microsoft.com/dotnet/sdk:8.0`) — restores NuGet packages, compiles, and publishes the application.
2. **Runtime Stage** (`mcr.microsoft.com/dotnet/aspnet:8.0`) — copies only the published output, runs as non-root user `appuser:appgroup` with UID 1001.

**Key security features:**
- Non-root user (UID 1001)
- HEALTHCHECK instruction at 30s intervals
- Drops all Linux capabilities in K8s
- readOnlyRootFilesystem-ready

### Build & Run Docker Image Manually

```bash
# Build
docker build -f docker/Dockerfile -t aspnetcore-api:latest .

# Run
docker run -d \
  --name aspnetcore-api \
  -p 5000:5000 \
  -e ASPNETCORE_ENVIRONMENT=Production \
  -e API_KEY=my-secret-key \
  aspnetcore-api:latest

# Verify
curl http://localhost:5000/health
```

---

## Jenkins Pipeline

### Setup Jenkins

1. Install Jenkins (Docker method recommended):
```bash
docker run -d --name jenkins \
  -p 8080:8080 -p 50000:50000 \
  -v jenkins_home:/var/jenkins_home \
  -v /var/run/docker.sock:/var/run/docker.sock \
  jenkins/jenkins:lts
```

2. Install required plugins:
   - Docker Pipeline
   - Kubernetes CLI
   - SonarQube Scanner
   - Blue Ocean
   - Credentials Binding

3. Add credentials in **Manage Jenkins → Credentials → System → Global**:
   - `docker-hub-credentials` — Username/Password for Docker Hub
   - `docker-registry-url` — Secret text with registry URL
   - `kubeconfig-file` — Secret file with your kubeconfig
   - `sonar-token` — Secret text for SonarQube (optional)

4. Create a **Multibranch Pipeline** job pointing to your repository.

### Pipeline Flow

```
Checkout → Restore & Build → Test → Docker Build & Scan → Push to Registry → Deploy to K8s
                                                         (main branch)       (main branch)
```

The Jenkinsfile is located at [`jenkins/Jenkinsfile`](jenkins/Jenkinsfile). It uses:

- **Declarative Pipeline syntax**
- **`when` blocks** to gate production stages to the `main` branch
- **`environment`** directives to inject credentials securely
- **Trivy** vulnerability scanner that fails the build on CRITICAL findings
- **`withKubeConfig`** for authenticated Kubernetes deployments

---

## Kubernetes Deployment

### Prerequisites

- A running Kubernetes cluster (local: `minikube` / `kind`, cloud: AKS/EKS/GKE)
- `kubectl` configured with cluster access
- Docker registry credentials stored as K8s secret

### Deploy to Kubernetes

```bash
# 1. Create namespace
kubectl create namespace production

# 2. Create registry pull secret
kubectl create secret docker-registry docker-registry-creds \
  --namespace=production \
  --docker-server=<your-registry> \
  --docker-username=<username> \
  --docker-password=<password>

# 3. Create secrets from .env values
kubectl create secret generic aspnetcore-api-secret \
  --namespace=production \
  --from-literal=DB_CONNECTION_STRING='your-connection-string' \
  --from-literal=API_KEY='your-api-key' \
  --from-literal=JWT_SECRET='your-jwt-secret'

# 4. Apply manifests
kubectl apply -f k8s/configmap.yaml
kubectl apply -f k8s/deployment.yaml
kubectl apply -f k8s/service.yaml
kubectl apply -f k8s/ingress.yaml
kubectl apply -f k8s/hpa.yaml

# 5. Verify
kubectl get all -n production
kubectl port-forward -n production svc/aspnetcore-api 5000:80
curl http://localhost:5000/health
```

### What Each Manifest Does

| File | Purpose |
|------|---------|
| `deployment.yaml` | 3 replicas, rolling updates, resource limits, liveness/readiness probes, non-root security context |
| `service.yaml` | ClusterIP service mapping port 80 → container port 5000 |
| `configmap.yaml` | Non-sensitive environment config (log level, URLs, environment name) |
| `secret.yaml` | Sensitive values template (DB connection, API keys, JWT secret) |
| `ingress.yaml` | TLS termination via cert-manager, NGINX ingress on `api.myapp.example.com` |
| `hpa.yaml` | HorizontalPodAutoscaler: scales 3→10 based on CPU (70%) and memory (80%) |

### K8s Resource Overview

```
┌──────────────────────────────────────┐
│              NAMESPACE               │
│             "production"             │
│                                      │
│  ┌─ Ingress ───────────────────────┐ │
│  │  api.myapp.example.com (TLS)   │ │
│  │  → Service:80                  │ │
│  └──────────────┬─────────────────┘ │
│                 │                    │
│  ┌─ Service (ClusterIP) ───────────┐ │
│  │  :80 → :5000                   │ │
│  └──────────────┬─────────────────┘ │
│                 │                    │
│  ┌─ Deployment ────────────────────┐ │
│  │  ┌───┐  ┌───┐  ┌───┐           │ │
│  │  │Pod│  │Pod│  │Pod│           │ │
│  │  └───┘  └───┘  └───┘           │ │
│  │  Resources: 100m-500m CPU       │ │
│  └─────────────────────────────────┘ │
│  ┌─ HPA ───────────────────────────┐ │
│  │  min: 3 → max: 10              │ │
│  │  CPU 70% / Memory 80%          │ │
│  └─────────────────────────────────┘ │
│                                      │
│  ┌─ ConfigMap ─── ┌─ Secret ───────┐ │
│  │  env config    │  sensitive env │ │
│  └────────────────└────────────────┘ │
└──────────────────────────────────────┘
```

---

## GitHub Actions CI/CD

An alternative to Jenkins, located at [`.github/workflows/ci-cd.yml`](.github/workflows/ci-cd.yml).

### Workflow Triggers

| Trigger | Behavior |
|---------|----------|
| Push to `main` | Full pipeline → Build → Docker → Deploy |
| Push to `develop` | Build & Test only |
| Tag `v*` | Build, Test, Docker push with version tag |
| PR to `main` | Build & Test (no deploy) |

### GitHub Secrets Required

Set these in **Settings → Secrets and variables → Actions**:

| Secret | Description |
|--------|-------------|
| `DOCKER_USERNAME` | Docker Hub username |
| `DOCKER_TOKEN` | Docker Hub access token (never use password) |
| `DOCKER_REGISTRY` | Registry URL (e.g., `docker.io/your-org`) |
| `KUBECONFIG` | Base64-encoded kubeconfig file |

### Workflow Diagram

```
┌──────────┐
│  push    │
│  (main)  │
└────┬─────┘
     │
     ▼
┌──────────┐    ┌────────────┐    ┌──────────┐
│  Build & │───▶│ Docker     │───▶│ Deploy   │
│  Test    │    │ Build+Push │    │ to K8s   │
└──────────┘    └────────────┘    └──────────┘
  ubuntu-latest  needs: build     needs: docker
  dotnet 10.0    docker buildx     kubectl apply
  trx reporter   gha cache         health check

┌──────────┐
│  PR to   │
│  main    │────▶ Build & Test only (no push, no deploy)
└──────────┘
```

---

## Health Checks

The API exposes three health endpoints:

| Endpoint | Purpose | Response |
|----------|---------|----------|
| `GET /health` | General health status | `{ status, timestamp, service, version, environment }` |
| `GET /health/ready` | Readiness probe (K8s) | `{ ready: true }` |
| `GET /health/live` | Liveness probe (K8s) | `{ live: true }` |

### Where Health Checks Are Used

- **Docker**: `HEALTHCHECK` instruction in Dockerfile (30s interval)
- **Docker Compose**: `healthcheck` block with curl
- **Kubernetes**: `livenessProbe` → `/health/live`, `readinessProbe` → `/health/ready`
- **Jenkins**: Verified via `curl` in post-deploy validation
- **GitHub Actions**: `curl --fail --retry 5` in deploy job

---

## Environment Variables

All configuration uses environment variables. **Never commit `.env` to Git.**

Copy the template and fill in your values:

```bash
cp .env.example .env
```

| Variable | Required | Default | Purpose |
|----------|----------|---------|---------|
| `ASPNETCORE_ENVIRONMENT` | No | `Production` | Runtime environment |
| `DOCKER_REGISTRY` | No | `localhost` | Container registry host |
| `IMAGE_TAG` | No | `latest` | Docker image tag |
| `API_PORT` | No | `5000` | Host port mapping |
| `API_KEY` | Yes* | — | API authentication key |
| `DB_CONNECTION_STRING` | Yes* | — | Database connection string |
| `JWT_SECRET` | Yes* | — | JWT signing secret |
| `LOG_LEVEL` | No | `Information` | Serilog log level |

> **\*Yes** = required in production. Not needed for basic local development.

### How Variables Flow Through the System

```
.env.example  ──▶  Developer copies to .env (local)
                      │
         ┌────────────┼────────────┐
         ▼            ▼            ▼
    Docker Compose  Jenkins     GitHub Actions
    docker-compose  Credentials   Secrets
    env_file +      Binding       → env context
    ${VARIABLE}     Plugin        in workflow
         │            │            │
         ▼            ▼            ▼
              ASP.NET Core App
         Environment.GetEnvironmentVariable()
```

---

## Security Considerations

This project is designed for public GitHub visibility. Follow these rules:

### DO NOT commit:
- `.env` files with real values (`.gitignore` blocks it)
- `appsettings.*.local.json` files
- kubeconfig files
- TLS certificates or private keys
- Any file containing real passwords, tokens, or connection strings

### What IS safe to commit:
- `.env.example` — template with empty values
- `k8s/secret.yaml` — references variables, not real secrets
- `Jenkinsfile` — uses `credentials()` function, no hardcoded values
- Pipeline scripts — all secrets come from CI/CD secret stores

### Security Features Built In:
- Non-root container user (UID 1001)
- Readiness & liveness probes on separate endpoints
- Trivy vulnerability scan blocks CRITICAL CVEs in Jenkins pipeline
- `capabilities.drop: [ALL]` in K8s pod security context
- TLS via cert-manager on ingress
- Docker HEALTHCHECK for container orchestration
- ConfigMap/Secret separation — sensitive data never in plain config

---

## Screenshots

> Place your deployment screenshots in the `screenshots/` directory.

### Recommended Screenshots to Capture:

1. **`docker-build.png`** — Terminal output of `docker build -f docker/Dockerfile -t aspnetcore-api .`
2. **`docker-compose-up.png`** — Terminal showing `docker compose up -d --build`
3. **`health-endpoint.png`** — Browser/curl showing `GET /health` JSON response
4. **`jenkins-pipeline.png`** — Jenkins Blue Ocean view of successful pipeline run
5. **`jenkins-stages.png`** — Stage view showing all stages green
6. **`k8s-dashboard.png`** — `kubectl get pods,svc,ingress -n production` output
7. **`github-actions.png`** — GitHub Actions workflow run summary
8. **`swagger-ui.png`** — Swagger UI at `/swagger` in development mode
9. **`trivy-scan.png`** — Trivy vulnerability scan results
10. **`hpa-scaling.png`** — HPA metrics showing pod scaling

### Template Table:

| Screenshot | Description |
|------------|-------------|
| ![Docker Build](screenshots/docker-build.png) | Multi-stage Docker build output |
| ![Docker Compose](screenshots/docker-compose-up.png) | Services starting with Docker Compose |
| ![Health Endpoint](screenshots/health-endpoint.png) | Health check JSON response |
| ![Jenkins Pipeline](screenshots/jenkins-pipeline.png) | Blue Ocean pipeline visualization |
| ![Jenkins Stages](screenshots/jenkins-stages.png) | Stage view with timings |
| ![K8s Resources](screenshots/k8s-dashboard.png) | Pods, Services, Ingress listing |
| ![GitHub Actions](screenshots/github-actions.png) | Workflow run in GitHub Actions |
| ![Swagger UI](screenshots/swagger-ui.png) | API documentation in Swagger |
| ![Vuln Scan](screenshots/trivy-scan.png) | Trivy vulnerability scan passing |
| ![HPA](screenshots/hpa-scaling.png) | Horizontal pod autoscaling in action |

---

## FAQ

**Q: Why two CI/CD systems (Jenkins + GitHub Actions)?**

This is a portfolio project. Jenkins represents a traditional self-hosted CI/CD setup (common in enterprises), while GitHub Actions represents cloud-native CI/CD. You can use either — pick the one that fits your environment.

**Q: Do I need a real Kubernetes cluster?**

No. For local testing, use:
- [Minikube](https://minikube.sigs.k8s.io/docs/): `minikube start && kubectl apply -f k8s/`
- [Kind](https://kind.sigs.k8s.io/): `kind create cluster && kubectl apply -f k8s/`
- Or skip K8s entirely and use Docker Compose.

**Q: What if I don't have SonarQube?**

Remove or comment the `SONAR_TOKEN` line in `Jenkinsfile` and skip the SonarQube plugin in Jenkins setup. Everything else works independently.

**Q: Can I use Azure DevOps instead of Jenkins?**

Yes. The pipeline logic is the same — you'd adapt the `Jenkinsfile` stages into an `azure-pipelines.yml` file. The Docker build, test, and K8s deploy commands are identical.

**Q: How do I rotate secrets in production?**

1. Update the secret value in your secret manager (K8s secret, GitHub secret, Jenkins credential)
2. Trigger a new deployment — the pods will restart with the new value
3. Never edit `k8s/secret.yaml` directly for production; it's a template only

---

## Tech Stack

| Category | Technology | Version |
|----------|-----------|---------|
| Runtime | ASP.NET Core | 10.0 |
| Language | C# | 12 |
| Container | Docker | 24+ |
| Orchestration | Docker Compose | v3.9 |
| CI/CD | Jenkins | LTS |
| CI/CD (alt) | GitHub Actions | — |
| Orchestration | Kubernetes | 1.29+ |
| Ingress | NGINX Ingress | — |
| TLS | cert-manager | — |
| Scanning | Trivy | latest |

---

## License

MIT — see [LICENSE](LICENSE) file.

---

## Author

**SOUMOJIT**
- GitHub: [@Soumojit](https://github.com/knight-sd007)
- LinkedIn: [Soumojit](https://linkedin.com/in/soumojit-d-0b8505172)

---

> **Pro Tip:** This project is designed to showcase DevOps skills. When presenting it in interviews, focus on: the multi-stage Docker build, the security scanning integration, the probe-based health checks in K8s, and the fact that all secrets are externalized via environment variables — never committed to Git.
