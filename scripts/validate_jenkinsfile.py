#!/usr/bin/env python3
"""
Static Validator for Jenkinsfile and CI/CD Pipeline Configuration
Performs deterministic syntax and safety checks on jenkins/Jenkinsfile.
"""

import sys
import re
from pathlib import Path

def validate_jenkinsfile(jenkinsfile_path: Path) -> bool:
    print(f"[*] Validating Jenkinsfile at: {jenkinsfile_path}")
    
    if not jenkinsfile_path.exists():
        print(f"[-] ERROR: Jenkinsfile not found at {jenkinsfile_path}")
        return False
        
    content = jenkinsfile_path.read_text(encoding="utf-8")
    errors = []
    warnings = []
    
    # 1. Structure Check
    if not content.startswith("pipeline"):
        errors.append("Jenkinsfile must begin with 'pipeline'")
        
    required_blocks = ["agent", "environment", "stages", "stage"]
    for block in required_blocks:
        if block not in content:
            errors.append(f"Missing required Declarative Pipeline block: '{block}'")
            
    # 2. Stage Verification
    expected_stages = [
        "Checkout",
        "Restore & Build",
        "Test",
        "Docker Build & Scan",
        "Push to Registry",
        "Deploy to Kubernetes"
    ]
    for stage in expected_stages:
        if f"stage('{stage}')" not in content and f'stage("{stage}")' not in content:
            errors.append(f"Missing required stage: '{stage}'")

    # 3. Path and Target Framework Verification
    if 'DockerAspNetCore.slnx' not in content:
        errors.append("SOLUTION must reference 'DockerAspNetCore.slnx'")
        
    if 'tests/DockerAspNetCore.Tests/DockerAspNetCore.Tests.csproj' not in content:
        errors.append("TEST_PROJECT must reference 'tests/DockerAspNetCore.Tests/DockerAspNetCore.Tests.csproj'")
        
    if 'docker/Dockerfile' not in content:
        errors.append("Dockerfile path in build step must reference 'docker/Dockerfile'")

    # 4. Security Audit - Hardcoded Credentials / Secrets
    secret_patterns = [
        (r'sk-[a-zA-Z0-9]{20,}', "OpenAI API Key"),
        (r'AIzaSy[a-zA-Z0-9_-]{33}', "Google API Key"),
        (r'AKIA[0-9A-Z]{16}', "AWS Access Key ID"),
        (r'docker login -u ["\']?[a-zA-Z0-9_-]+["\']? -p ["\']?[^$]', "Hardcoded Docker password in login"),
        (r'password\s*=\s*["\'][^"\']{4,}["\']', "Hardcoded password string"),
        (r'BEGIN\s+(RSA|OPENSSH|EC|PRIVATE)\s+KEY', "Private Key Material")
    ]
    
    for pattern, desc in secret_patterns:
        if re.search(pattern, content):
            errors.append(f"Hardcoded secret detected ({desc})")

    # 5. Credential Binding Verification
    if "credentials('docker-hub-credentials')" not in content:
        errors.append("Docker credentials must use Jenkins credentials binding ('docker-hub-credentials')")
        
    if "credentials('kubeconfig-file')" not in content:
        errors.append("Kubernetes config must use Jenkins credentials binding ('kubeconfig-file')")

    # 6. Destructive Shell Command Audit
    destructive_patterns = [
        (r'rm -rf /', "Dangerous root recursive delete"),
        (r'kubectl delete namespace', "Destructive namespace deletion"),
        (r'kubectl delete all', "Destructive resource deletion")
    ]
    
    for pattern, desc in destructive_patterns:
        if re.search(pattern, content):
            errors.append(f"Destructive shell command detected ({desc})")

    # Report results
    print(f"\n[+] Total Checks Completed.")
    if warnings:
        print(f"[!] Warnings ({len(warnings)}):")
        for w in warnings:
            print(f"    - {w}")
            
    if errors:
        print(f"[-] Validation FAILED with {len(errors)} error(s):")
        for e in errors:
            print(f"    - {e}")
        return False

    print("[+] STATIC JENKINSFILE VALIDATION PASSED SUCCESSFULLY.")
    return True

if __name__ == "__main__":
    repo_root = Path(__file__).resolve().parent.parent
    jenkins_file = repo_root / "jenkins" / "Jenkinsfile"
    success = validate_jenkinsfile(jenkins_file)
    sys.exit(0 if success else 1)
