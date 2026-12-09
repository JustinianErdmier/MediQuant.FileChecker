namespace FileAuditor.Services.Reporting;

/// <summary>The formatting rules both plain-text reports share: label padding, invariant counts, local timestamps, one-line values and the common header lines.</summary>
public static class ReportFormat
{
    /// <summary>The column, 17 characters from the left, at which every value starts: the longest label (<c>Project folder:</c>, 15 characters) plus a two-space gap.</summary>
    private const int LabelWidth = 17;

    /// <summary>The gap between the columns of a report line: an Other errors line's, and the Path column and ID column parts of a Tables entry.</summary>
    public const string ColumnGap = "   ";

    /// <summary>The line ending of every report.</summary>
    public const string NewLine = "\r\n";

    /// <summary>Joins the lines into the report text.</summary>
    /// <param name="lines">The report's lines.</param>
    /// <returns>The report, with CRLF line endings and a trailing line break.</returns>
    public static string Join(IEnumerable<string> lines)
    {
        StringBuilder stringBuilder = new();

        foreach (string line in lines)
        {
            stringBuilder.Append(line)
                         .Append(NewLine);
        }

        return stringBuilder.ToString();
    }

    /// <summary>Adds the Tables block: each table's name, then its path column and, when asked, its ID column, the ID column parts aligned across the entries.</summary>
    /// <param name="lines">The report's lines.</param>
    /// <param name="targets">The tables of the run, in run order.</param>
    /// <param name="includeIdColumns">Whether each entry's second line also names the ID column.</param>
    public static void AddTableLines(List<string> lines, IReadOnlyList<IndexTarget> targets, bool includeIdColumns)
    {
        string[] pathParts = [.. targets.Select(target => $"Path column: {Flatten(target.PathColumn)}")];

        int pathWidth = pathParts.Length is 0 ? 0 : pathParts.Max(part => part.Length);

        for (int index = 0; index < targets.Count; index++)
        {
            IndexTarget target = targets[index];

            lines.Add(index is 0 ? Labelled(label: "Tables:", target.DisplayName) : Indented(target.DisplayName, extra: 0));

            if (includeIdColumns)
            {
                string idPart = $"ID column: {(string.IsNullOrWhiteSpace(target.IdColumn) ? "(none)" : Flatten(target.IdColumn))}";

                lines.Add(Indented(pathParts[index].PadRight(pathWidth) + ColumnGap + idPart, extra: 2));
            }
            else
            {
                lines.Add(Indented(pathParts[index], extra: 2));
            }
        }
    }

    /// <summary>Adds the Project folder, Project stage and Audit stage lines; a custom report location has no project lines.</summary>
    /// <param name="lines">The report's lines.</param>
    /// <param name="settings">The settings the run used.</param>
    public static void AddProjectLines(List<string> lines, AppSettings settings)
    {
        if (settings.UseCustomReportLocation)
        {
            return;
        }

        lines.Add(Labelled(label: "Project folder:", settings.ProjectFolder));
        lines.Add(Labelled(label: "Project stage:", StageLabel(settings.ProjectStage)));
        lines.Add(Labelled(label: "Audit stage:", StageLabel(settings.AuditStage)));
    }

    /// <summary>Adds the blank line and the Started, Finished, Elapsed and Result lines.</summary>
    /// <param name="lines">The report's lines.</param>
    /// <param name="startedUtc">When the run started, in UTC.</param>
    /// <param name="finishedUtc">When the run finished, in UTC.</param>
    /// <param name="result">How the run ended.</param>
    /// <param name="failureMessage">The failure message, used only for a failed run.</param>
    public static void AddTimingLines(List<string> lines, DateTime startedUtc, DateTime finishedUtc, AuditResultKinds result, string? failureMessage)
    {
        lines.Add(string.Empty);
        lines.Add(Labelled(label: "Started:", Timestamp(startedUtc.ToLocalTime())));
        lines.Add(Labelled(label: "Finished:", Timestamp(finishedUtc.ToLocalTime())));
        lines.Add(Labelled(label: "Elapsed:", Elapsed(finishedUtc - startedUtc)));
        lines.Add(Labelled(label: "Result:", ResultText(result, failureMessage)));
    }

    /// <summary>Formats a labelled value: the label padded to the label width, then the value on one line.</summary>
    /// <param name="label">The label, with its colon.</param>
    /// <param name="value">The value.</param>
    /// <returns>The line, without trailing white space.</returns>
    public static string Labelled(string label, string value) => (label.PadRight(LabelWidth) + Flatten(value)).TrimEnd();

    /// <summary>Formats a line that continues the previous labelled value: the label's width in spaces, then the value on one line.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The line, without trailing white space.</returns>
    public static string Continued(string value) => (new string(c: ' ', LabelWidth) + Flatten(value)).TrimEnd();

    /// <summary>Formats a line at the value column plus extra spaces, such as the second line of a table's entry in the header.</summary>
    /// <param name="value">The value.</param>
    /// <param name="extra">How many spaces to indent past the value column.</param>
    /// <returns>The line, without trailing white space.</returns>
    public static string Indented(string value, int extra) => (new string(c: ' ', LabelWidth + extra) + Flatten(value)).TrimEnd();

    /// <summary>Formats a count with thousands separators, in the invariant culture.</summary>
    /// <param name="value">The count.</param>
    /// <returns>The text, such as <c>48,207</c>.</returns>
    public static string Count(long value) => value.ToString(format: "N0", CultureInfo.InvariantCulture);

    /// <summary>Formats a local time stamp.</summary>
    /// <param name="value">The local time.</param>
    /// <returns>The text, such as <c>2026-11-08 14:02:11</c>.</returns>
    public static string Timestamp(DateTime value) => value.ToString(format: "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    /// <summary>Formats an elapsed time as <c>HH:mm:ss</c>, with the hours counting past 24 and a negative time as zero.</summary>
    /// <param name="elapsed">The elapsed time.</param>
    /// <returns>The text.</returns>
    public static string Elapsed(TimeSpan elapsed)
    {
        TimeSpan clamped = elapsed < TimeSpan.Zero ? TimeSpan.Zero : elapsed;
        long     hours   = (long)clamped.TotalHours;

        return string.Create(CultureInfo.InvariantCulture, $"{hours:00}:{clamped.Minutes:00}:{clamped.Seconds:00}");
    }

    /// <summary>Keeps a value on one line, so a multi-line system or SQL message cannot break the layout.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text with each line break replaced by a space.</returns>
    public static string Flatten(string text)
        => text.Replace(oldValue: "\r\n", newValue: " ")
               .Replace(oldChar: '\n', newChar: ' ')
               .Replace(oldChar: '\r', newChar: ' ');

    /// <summary>Gets the text of the Result line.</summary>
    /// <param name="result">How the run ended.</param>
    /// <param name="failureMessage">The failure message, used only for a failed run.</param>
    /// <returns>The text, such as <c>Completed</c>; a failed run carries its message on the same line.</returns>
    private static string ResultText(AuditResultKinds result, string? failureMessage)
        => result switch
        {
            AuditResultKinds.Completed     => "Completed",
            AuditResultKinds.StoppedByUser => "Stopped by user",
            AuditResultKinds.Failed        => $"Failed — {Flatten(failureMessage ?? string.Empty)}".TrimEnd(),
            var _                          => throw new UnreachableException()
        };

    /// <summary>The report label of a project stage.</summary>
    /// <param name="stage">The project stage.</param>
    /// <returns>The label.</returns>
    private static string StageLabel(ProjectStages stage)
        => stage switch
        {
            ProjectStages.Sample => "Sample",
            ProjectStages.Final  => "Final",
            var _                => throw new UnreachableException()
        };

    /// <summary>The report label of an audit stage.</summary>
    /// <param name="stage">The audit stage.</param>
    /// <returns>The label.</returns>
    private static string StageLabel(AuditStages stage)
        => stage switch
        {
            AuditStages.Interim => "Interim",
            AuditStages.Final   => "Final",
            var _               => throw new UnreachableException()
        };
}
