namespace ResumeJobMatcher.Options;

/// <summary>Settings for secure resume file storage (bound from "Storage" in appsettings.json).</summary>
public class StorageOptions
{
    public string RootPath { get; set; } = "App_Data/uploads";
    public long MaxFileSizeBytes { get; set; } = 5 * 1024 * 1024;
}
