# Git Overview CLI

A command-line application that scans directories for git repositories and lists those with pending changes.

## Features

- 🔍 Recursively scans directories for git repositories
- 📊 Checks each repository for pending changes
- 📋 Provides detailed status information including:
  - Untracked files
  - Modified files  
  - Staged files
  - Deleted files
  - Current branch name
- 🚀 Fast async scanning
- 🛡️ Handles access permission issues gracefully
- 🎯 Skips common build/dependency directories (node_modules, bin, obj, packages)

## Requirements

- .NET 9.0 or later
- Git command-line tools installed and available in PATH

## Usage

### Basic Usage
```bash
dotnet run
```
Scans the current directory and all subdirectories.

### Scan Specific Directory
```bash
dotnet run "C:\path\to\scan"
```
Scans the specified directory and all subdirectories.

### Build and Run Executable
```bash
dotnet build
dotnet run
```

Or publish as a standalone executable:
```bash
dotnet publish -c Release --self-contained
```

## Sample Output

```
Scanning for git repositories with pending changes in: D:\dev
------------------------------------------------------------
Found 2 repositories with pending changes:

📁 D:\dev\myproject
   🆕 3 untracked files
   📝 2 modified files
   🌿 Branch: feature/new-functionality

📁 D:\dev\anotherproject
   ✅ 1 staged files
   📝 1 modified files
   🌿 Branch: main

Total repositories scanned: 15
```

## How It Works

1. **Discovery**: Recursively scans directories looking for `.git` folders
2. **Optimization**: Skips nested repositories and common build directories
3. **Status Check**: Uses `git status --porcelain` to get machine-readable status
4. **Branch Info**: Uses `git branch --show-current` to get current branch
5. **Reporting**: Displays only repositories with pending changes

## Error Handling

- Gracefully handles directories without access permissions
- Continues scanning even if individual git commands fail
- Provides warning messages for problematic repositories
- Non-zero exit code if the specified search path doesn't exist

## Performance

The application uses async/await patterns for optimal performance when scanning large directory trees with many repositories.