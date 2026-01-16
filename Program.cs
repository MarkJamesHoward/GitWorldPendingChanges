using System.Diagnostics;
using System.Text;

class Program
{
    static async Task Main(string[] args)
    {
        string searchPath = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
        
        if (!Directory.Exists(searchPath))
        {
            Console.WriteLine($"Error: Directory '{searchPath}' does not exist.");
            Environment.Exit(1);
        }

        Console.WriteLine($"Scanning for git repositories with pending changes in: {searchPath}");
        Console.WriteLine(new string('-', 60));

        var gitRepos = await FindGitRepositories(searchPath);
        var reposWithChanges = new List<(string path, GitStatus status)>();

        foreach (var repoPath in gitRepos)
        {
            var status = await GetGitStatus(repoPath);
            if (status.HasChanges)
            {
                reposWithChanges.Add((repoPath, status));
            }
        }

        if (reposWithChanges.Count == 0)
        {
            Console.WriteLine("[OK] No repositories with pending changes found!");
        }
        else
        {
            Console.WriteLine($"Found {reposWithChanges.Count} repositories with pending changes:\n");

            foreach (var (path, status) in reposWithChanges)
            {
                Console.WriteLine($"[REPO] {path}");
                if (status.UntrackedFiles > 0)
                    Console.WriteLine($"   [NEW] {status.UntrackedFiles} untracked files");
                if (status.ModifiedFiles > 0)
                    Console.WriteLine($"   [MOD] {status.ModifiedFiles} modified files");
                if (status.StagedFiles > 0)
                    Console.WriteLine($"   [STAGED] {status.StagedFiles} staged files");
                if (status.DeletedFiles > 0)
                    Console.WriteLine($"   [DEL] {status.DeletedFiles} deleted files");
                if (!string.IsNullOrEmpty(status.CurrentBranch))
                    Console.WriteLine($"   [BRANCH] {status.CurrentBranch}");
                Console.WriteLine();
            }
        }

        Console.WriteLine($"Total repositories scanned: {gitRepos.Count}");
    }

    static async Task<List<string>> FindGitRepositories(string searchPath)
    {
        var gitRepos = new List<string>();
        
        await Task.Run(() =>
        {
            try
            {
                FindGitRepositoriesRecursive(searchPath, gitRepos);
            }
            catch (UnauthorizedAccessException)
            {
                // Skip directories we can't access
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Error scanning directory {searchPath}: {ex.Message}");
            }
        });

        return gitRepos;
    }

    static void FindGitRepositoriesRecursive(string directory, List<string> gitRepos)
    {
        try
        {
            // Check if current directory is a git repository
            var gitDir = Path.Combine(directory, ".git");
            if (Directory.Exists(gitDir) || File.Exists(gitDir)) // .git can be a file in case of git worktrees
            {
                gitRepos.Add(directory);
                return; // Don't search subdirectories of a git repo
            }

            // Search subdirectories
            var subdirectories = Directory.GetDirectories(directory);
            foreach (var subdirectory in subdirectories)
            {
                var dirName = Path.GetFileName(subdirectory);
                // Skip common directories that are unlikely to contain repos
                if (dirName.StartsWith('.') && dirName != ".git" || 
                    dirName.Equals("node_modules", StringComparison.OrdinalIgnoreCase) ||
                    dirName.Equals("bin", StringComparison.OrdinalIgnoreCase) ||
                    dirName.Equals("obj", StringComparison.OrdinalIgnoreCase) ||
                    dirName.Equals("packages", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                FindGitRepositoriesRecursive(subdirectory, gitRepos);
            }
        }
        catch (UnauthorizedAccessException)
        {
            // Skip directories we can't access
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Warning: Error accessing directory {directory}: {ex.Message}");
        }
    }

    static async Task<GitStatus> GetGitStatus(string repoPath)
    {
        try
        {
            var status = new GitStatus();

            // Get current branch
            var branchResult = await RunGitCommand(repoPath, "branch --show-current");
            status.CurrentBranch = branchResult.Trim();

            // Get status in porcelain format for easier parsing
            var statusResult = await RunGitCommand(repoPath, "status --porcelain");
            
            if (string.IsNullOrWhiteSpace(statusResult))
            {
                return status; // No changes
            }

            var lines = statusResult.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            
            foreach (var line in lines)
            {
                if (line.Length >= 2)
                {
                    var indexStatus = line[0];
                    var workingTreeStatus = line[1];

                    // Count different types of changes
                    if (indexStatus == 'A' || indexStatus == 'M' || indexStatus == 'D' || indexStatus == 'R' || indexStatus == 'C')
                    {
                        status.StagedFiles++;
                    }

                    if (workingTreeStatus == 'M')
                    {
                        status.ModifiedFiles++;
                    }
                    else if (workingTreeStatus == 'D')
                    {
                        status.DeletedFiles++;
                    }
                    else if (indexStatus == '?' && workingTreeStatus == '?')
                    {
                        status.UntrackedFiles++;
                    }
                }
            }

            return status;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Warning: Error getting git status for {repoPath}: {ex.Message}");
            return new GitStatus();
        }
    }

    static async Task<string> RunGitCommand(string workingDirectory, string arguments)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "git",
                Arguments = arguments,
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.Start();
        var output = await process.StandardOutput.ReadToEndAsync();
        var error = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0 && !string.IsNullOrEmpty(error))
        {
            throw new InvalidOperationException($"Git command failed: {error}");
        }

        return output;
    }
}

class GitStatus
{
    public string CurrentBranch { get; set; } = string.Empty;
    public int UntrackedFiles { get; set; }
    public int ModifiedFiles { get; set; }
    public int StagedFiles { get; set; }
    public int DeletedFiles { get; set; }
    
    public bool HasChanges => UntrackedFiles > 0 || ModifiedFiles > 0 || StagedFiles > 0 || DeletedFiles > 0;
}
