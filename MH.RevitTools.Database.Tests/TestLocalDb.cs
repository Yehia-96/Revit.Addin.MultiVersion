using System;
using System.Text.RegularExpressions;
using MH.RevitTools.Database.Connection;

namespace MH.RevitTools.Database.Tests;

/// <summary>
/// The server the database tests use: this PC's LocalDB, by its name. A packaged app, such as the Claude desktop app, can't find
/// LocalDB by name, only by its pipe. MH_TESTS_LOCALDB holds that there: np: and the pipe the last such line of the instance's
/// error.log has, e.g. np:\\.\pipe\LOCALDB#1A2B3C4D\tsql\query. It's a new one each time LocalDB starts, and it doesn't start
/// LocalDB. Never another server, as the tests make databases of their own there and drop them.
/// </summary>
internal static class TestLocalDb
{
    private const string PipeVariable = "MH_TESTS_LOCALDB";

    private static readonly string Pipe = ReadPipe();

    /// <summary>Signed in with Windows. By its pipe, SqlClient wants LocalDB's own certificate trusted; by its name, it doesn't look at it.</summary>
    public static ConnectionSettings Settings(string database) =>
        new(Pipe ?? @"(localdb)\MSSQLLocalDB", database, true, null, null, true, trustServerCertificate: Pipe != null);

    private static string ReadPipe()
    {
        string pipe = Environment.GetEnvironmentVariable(PipeVariable)?.Trim();
        if (string.IsNullOrEmpty(pipe))
            return null;
        if (!Regex.IsMatch(pipe, @"^np:\\\\\.\\pipe\\LOCALDB#[0-9A-F]+\\tsql\\query$", RegexOptions.IgnoreCase))
            throw new InvalidOperationException(PipeVariable + @" has to be this PC's LocalDB, as np:\\.\pipe\LOCALDB#1A2B3C4D\tsql\query, not: " + pipe);
        return pipe;
    }
}
