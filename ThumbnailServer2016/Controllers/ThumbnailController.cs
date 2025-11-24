using Microsoft.AspNetCore.Mvc;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;

[ApiController]
public class ThumbnailController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public ThumbnailController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("/get_thumbnail.aspx")]
    public IActionResult GetThumbnail([FromQuery] string v)
    {
        if (string.IsNullOrEmpty(v) || !_dbContext.videos.Any(video => video.Rid == v))
        {
            return DefaultThumbnail();
        }

        var video = _dbContext.videos.FirstOrDefault(video => video.Rid == v);

        if (video == null)
        {
            return DefaultThumbnail();
        }

        var videoPath = "/mnt/d/eracast/storage/app/videos/" + v + "/";
        var thumbnailPath = videoPath + "hqdefault.jpg";
        var originalThumbnailPath = videoPath + video.Thumbnail;

        Response.Headers["Cache-Control"] = "public, max-age=3600";

        if (System.IO.File.Exists(thumbnailPath))
        {
            Response.Headers["Content-Disposition"] = "inline; filename=\"hqdefault.jpg\"";
            var file = File(System.IO.File.ReadAllBytes(thumbnailPath), "image/jpeg");
            return file;
        }

        
        if (!System.IO.File.Exists(originalThumbnailPath))
        {
            Response.Headers["Content-Disposition"] = "inline; filename=\"hqdefault.jpg\"";
            return DefaultThumbnail();
        }

        GenerateThumbnail(originalThumbnailPath, thumbnailPath);

        if (System.IO.File.Exists(thumbnailPath))
        {
            Response.Headers["Content-Disposition"] = "inline; filename=\"hqdefault.jpg\"";
            return File(System.IO.File.ReadAllBytes(thumbnailPath), "image/jpeg", "hqdefault.jpg");
        }
        else
        {
            Response.Headers["Content-Disposition"] = "inline; filename=\"hqdefault.jpg\"";
            return DefaultThumbnail();
        }
    }

    private void GenerateThumbnail(string inputPath, string outputPath)
    {
        var ffmpegCommand = "ffmpeg -y -i " + inputPath + " -vf \"\"scale='if(gt(a,4/3),120,-1)':'if(gt(a,4/3),-1,90)',pad=120:90:(ow-iw)/2:(oh-ih)/2+2\"\" -vframes 1 " + outputPath;
        ExecuteFFmpegCommand(ffmpegCommand);

        var webpOutputPath = System.IO.Path.ChangeExtension(outputPath, "webp");
        var webpCommand = "ffmpeg -y -i " + inputPath + " -vf \"\"scale='if(gt(a,4/3),120,-1)':'if(gt(a,4/3),-1,90)',pad=120:90:(ow-iw)/2:(oh-ih)/2+2\"\" -vframes 1 " + webpOutputPath;
        ExecuteFFmpegCommand(webpCommand);
    }

    private void ExecuteFFmpegCommand(string command)
    {
        Console.WriteLine("Executing: " + command);
        /* for windows, uncomment if been hosted on windows
        string shell, shellArgs;

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            shell = "cmd";
            shellArgs = $"/c {command}";
        }
        else
        {
            shell = "/bin/bash";
            shellArgs = $"-c \"{command}\"";
        }

        var processInfo = new ProcessStartInfo(shell, shellArgs)
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using (var process = Process.Start(processInfo))
        {
            if (process != null)
            {
                process.WaitForExit();
            }
        }
        */
        ProcessStartInfo startInfo = new ProcessStartInfo("bash", $"-c \"{command}\"")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        Process process = Process.Start(startInfo);

        process.OutputDataReceived += (sender, e) =>
        {
            if (e.Data != null)
            {
                Console.WriteLine(e.Data);
            }
        };

        process.ErrorDataReceived += (sender, e) =>
        {
            if (e.Data != null)
            {
                Console.WriteLine($"ERROR: {e.Data}");
            }
        };

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        process.WaitForExit();
    }

    private IActionResult DefaultThumbnail()
    {
        var defaultThumbnailPath = Path.Combine("/mnt/d/eracast/storage/app/thumbs/", "default.jpg");
        Response.Headers["Content-Disposition"] = "inline; filename=\"hqdefault.jpg\"";
        return File(System.IO.File.ReadAllBytes(defaultThumbnailPath), "image/jpeg", "hqdefault.jpg");
    }
}
