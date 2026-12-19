using System.Runtime.CompilerServices;
using Serilog;
using Serilog.Core;

namespace MovieInfoBackend.Helpers;

public static class AppLog
{
    // The logger for the code calling this, whose class and method are then logged with the message (see the console's
    // outputTemplate in appsettings.json), e.g. "MovieEndpoint.GetImdbId". Log through this instead of Serilog's own
    // static Log: AppLog.Here().Debug(...). The compiler fills in both parameters, so never pass them (other than to
    // pass on the ones the compiler filled in for a helper's own caller, as EndpointHelper.OrNullOnFailure does).
    //
    // The class is taken from the name of the file, so it is only right for a class in a file of its own name. Code
    // without a method name of its own is logged by class alone: constructors, and Program.cs (top-level statements).
    // A lambda is logged as the method it is written in, so an endpoint's handler is e.g. "MovieEndpoint.Map".
    public static Serilog.ILogger Here([CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "")
    {
        return Log.ForContext(Constants.SourceContextPropertyName, GetCaller(filePath, memberName));
    }

    public static string GetCaller(string filePath, string memberName)
    {
        // Not Path.GetFileNameWithoutExtension: the path is from the machine the app was built on, which need not
        // separate folders the way the one it runs on does
        string fileName = filePath[(filePath.LastIndexOfAny(['/', '\\']) + 1)..];
        int extensionStart = fileName.LastIndexOf('.');
        string className = extensionStart > 0 ? fileName[..extensionStart] : fileName;

        // The compiler's own names: ".ctor" for a constructor, "<Main>$" for top-level statements
        bool hasOwnName = memberName != "" && memberName[0] != '.' && memberName[0] != '<';

        return hasOwnName ? $"{className}.{memberName}" : className;
    }

    // A value that came with a request (or was put together from one), as it may be logged: without line breaks, so
    // that it can't pass for the start of another log entry
    public static string? OnOneLine(string? value)
    {
        return value?.Replace("\r", "", StringComparison.Ordinal).Replace("\n", "", StringComparison.Ordinal);
    }
}
