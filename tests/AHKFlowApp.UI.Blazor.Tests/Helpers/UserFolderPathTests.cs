using AHKFlowApp.UI.Blazor.Helpers;
using FluentAssertions;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Helpers;

public sealed class UserFolderPathTests
{
    [Theory]
    [InlineData(@"C:\Users\jane\Documents", "jane", @"%USERPROFILE%\Documents")]
    [InlineData("d:/USERS/jane/Documents", "jane", "%USERPROFILE%/Documents")]
    [InlineData(@"C:\Users\Jane Doe", "Jane Doe", "%USERPROFILE%")]
    [InlineData(@"C:\Users\Jane Doe\a.txt", "Jane Doe", @"%USERPROFILE%\a.txt")]
    [InlineData(@"C:\Users\Public)Smith\x", "Public)Smith", @"%USERPROFILE%\x")]
    [InlineData(@"C:\Users\%USERNAME%\Documents", "%USERNAME%", @"%USERPROFILE%\Documents")]
    [InlineData("notepad.exe \"C:\\Users\\Jane Doe\\a.txt\"", "Jane Doe", "notepad.exe \"%USERPROFILE%\\a.txt\"")]
    [InlineData("chrome.exe \"--user-data-dir=C:\\Users\\Jane Doe\\x\"", "Jane Doe",
        "chrome.exe \"--user-data-dir=%USERPROFILE%\\x\"")]
    [InlineData(@"explorer.exe C:\Users\O'Brien", "O'Brien", "explorer.exe %USERPROFILE%")]
    [InlineData(@"robocopy C:\Users\jane D:\backup", "jane", @"robocopy %USERPROFILE% D:\backup")]
    [InlineData("robocopy \"C:\\Users\\jane\" backup\\daily", "jane", "robocopy \"%USERPROFILE%\" backup\\daily")]
    [InlineData(@"code C:\Users\jane --new-window", "jane", "code %USERPROFILE% --new-window")]
    [InlineData(@"xcopy C:\Users\jane /s", "jane", "xcopy %USERPROFILE% /s")]
    [InlineData(@"tool.exe C:\Users\jane https://example.com", "jane", "tool.exe %USERPROFILE% https://example.com")]
    [InlineData("powershell -Command \"ls 'C:\\Users\\jane'; pause\"", "jane",
        "powershell -Command \"ls '%USERPROFILE%'; pause\"")]
    [InlineData(@"robocopy C:\Users\jane\a C:\Users\bob\b", "jane", @"robocopy %USERPROFILE%\a %USERPROFILE%\b")]
    [InlineData(@"robocopy C:\Users\Public\a C:\Users\jane\b", "jane", @"robocopy C:\Users\Public\a %USERPROFILE%\b")]
    [InlineData(@"tool.exe C:\Users\jane,C:\Users\bob;D:\x", "jane", @"tool.exe %USERPROFILE%,%USERPROFILE%;D:\x")]
    [InlineData(@"cmd /k cd /d C:\Users\jane&&npm start", "jane", @"cmd /k cd /d %USERPROFILE%&&npm start")]
    [InlineData(@"robocopy C:\Users\..\Windows C:\Users\jane\b", "jane", @"robocopy C:\Users\..\Windows %USERPROFILE%\b")]
    public void Target_NamesTheFirstFolder_AndReplacesEveryOne(string target, string name, string replaced)
    {
        UserFolderPath.FirstInTarget(target).Should().Be(name);
        UserFolderPath.UseUserProfile(target).Should().Be(replaced);
        UserFolderPath.FirstInTarget(replaced).Should().BeNull();
    }

    [Theory] // backlog 261
    [InlineData(@"explorer.exe C:\Users\Jane Doe\x")]
    [InlineData(@"explorer.exe C:\Users\Jane Doe")]
    [InlineData(@"explorer.exe C:\Users\Jane - Work\x")]
    [InlineData(@"robocopy C:\Users\jane backup\daily")]
    [InlineData("cmd /c \"robocopy C:\\Users\\jane backup\\daily\"")]
    [InlineData(@"robocopy C:\Users\jane\a C:\Users\Jane Doe\b")]
    public void Target_WithAnUnclearFolderName_Warns_AndHasNoCorrection(string target)
    {
        UserFolderPath.FirstInTarget(target).Should().NotBeNull();
        UserFolderPath.UseUserProfile(target).Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(@"C:\Users\")]
    [InlineData(@"C:\Users\Public\Desktop")]
    [InlineData(@"c:\users\default")]
    [InlineData(@"C:\Users\Default User\x")]
    [InlineData(@"C:\Users\All Users")]
    [InlineData(@"explorer.exe C:\Users\All Users")]
    [InlineData(@"cmd /k cd /d C:\Users\Public&&dir")]
    [InlineData(@"C:\Users\..\Windows\System32")]
    [InlineData(@"C:\Users\.\jane\Documents")]
    [InlineData("powershell -Command \"ls ('C:\\Users\\' + $env:USERNAME)\"")]
    [InlineData("https://example.com/Users/jane")]
    [InlineData(@"%USERPROFILE%\Documents")]
    public void Target_WithoutAUserFolder_NamesNothing(string? target) =>
        UserFolderPath.FirstInTarget(target).Should().BeNull();

    [Theory]
    [InlineData("return\nRun('C:\\Users\\jane')", "jane")]
    [InlineData("Run('C:\\Users\\Jane Doe')", "Jane Doe")]
    [InlineData("Run('explorer.exe C:\\Users\\jane')", "jane")]
    [InlineData("Run(\"explorer.exe C:\\Users\\O'Brien\")", "O'Brien")]
    [InlineData("Run(\"explorer.exe `\"C:\\Users\\Jane Doe`\"\")", "Jane Doe")]
    [InlineData(":*:;docs::C:\\Users\\jane\\Documents", "jane")]
    [InlineData("  ; C:\\Users\\jane\nRun(\"C:\\Users\\bob\\x\")", "bob")]
    [InlineData("; C:\\Users\\jane\\x", null)]
    [InlineData("Run(\"C:\\Users\\\" A_UserName \"\\x\")", null)]
    [InlineData("Run('C:\\Users\\' A_UserName '\\x')", null)]
    [InlineData("Run(EnvGet(\"USERPROFILE\") \"\\Documents\")", null)]
    [InlineData("FileAppend(\"C:\\Users\\Public`n\", f)", null)]
    [InlineData("Send(\"C:\\Users\\jane`tDone\")", "jane")]
    [InlineData("Run(Format(\"C:\\Users\\{}\\Documents\", A_UserName))", null)]
    [InlineData("::docs::C:\\Users\\O'Brien\\Documents", "O'Brien")]
    [InlineData("Run(Format(\"C:\\Users\\{1:s}\\x\", A_UserName))", null)]
    [InlineData("Run(\"C:\\Users\\{Jane}\\Documents\")", "{Jane}")]
    public void Code_ReadsEachString_AndSkipsCommentLines(string code, string? name) =>
        UserFolderPath.FirstInCode(code).Should().Be(name);
}
