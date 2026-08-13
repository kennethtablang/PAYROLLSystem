using PAYROLLSystem.Server.Features.Attendance.Import;

namespace PAYROLLSystem.Tests;

public class DelimitedTextReaderTests
{
    [Fact]
    public void ReadsCommaSeparatedRows()
    {
        var rows = DelimitedTextReader.Read("a,b,c\n1,2,3\n");

        Assert.Equal(2, rows.Count);
        Assert.Equal(["a", "b", "c"], rows[0]);
        Assert.Equal(["1", "2", "3"], rows[1]);
    }

    [Fact]
    public void DetectsTabDelimiter()
    {
        var rows = DelimitedTextReader.Read("a\tb\tc\n1\t2\t3\n");

        Assert.Equal(["a", "b", "c"], rows[0]);
    }

    // A name field containing a comma must not split the row — the reason a plain
    // Split(',') is not good enough for real exports.
    [Fact]
    public void RespectsQuotedFieldsContainingTheDelimiter()
    {
        var rows = DelimitedTextReader.Read("id,name,date\n1,\"Cruz, Maria\",2026-08-03\n");

        Assert.Equal(3, rows[1].Length);
        Assert.Equal("Cruz, Maria", rows[1][1]);
    }

    [Fact]
    public void HandlesEscapedQuotesAndCrLf()
    {
        var rows = DelimitedTextReader.Read("a,b\r\n\"say \"\"hi\"\"\",2\r\n");

        Assert.Equal("say \"hi\"", rows[1][0]);
    }
}

public class DtrImportParserTests
{
    private static List<string[]> Csv(string content) => DelimitedTextReader.Read(content);

    // ---- daily layout ----------------------------------------------------

    [Fact]
    public void ParsesDailyLayoutWithIsoDates()
    {
        var result = DtrImportParser.Parse(Csv(
            "Employee No,Date,Time In,Time Out\n" +
            "EMP-0001,2026-08-03,08:00,17:00\n" +
            "EMP-0001,2026-08-04,08:15,17:30\n"));

        Assert.Equal(DtrLayout.Daily, result.Layout);
        Assert.Empty(result.Issues);
        Assert.Equal(2, result.Rows.Count);

        var first = result.Rows.First();
        Assert.Equal("EMP-0001", first.EmployeeKey);
        Assert.Equal(new DateOnly(2026, 8, 3), first.Date);
        Assert.Equal(new TimeOnly(8, 0), first.TimeIn);
        Assert.Equal(new TimeOnly(17, 0), first.TimeOut);
    }

    [Fact]
    public void ReadsTwelveHourTimesAndBreakColumns()
    {
        var result = DtrImportParser.Parse(Csv(
            "EmpID,Date,Time In,Break Out,Break In,Time Out\n" +
            "EMP-0001,2026-08-03,8:00 AM,12:00 PM,1:00 PM,5:30 PM\n"));

        var row = result.Rows.Single();
        Assert.Equal(new TimeOnly(8, 0), row.TimeIn);
        Assert.Equal(new TimeOnly(12, 0), row.BreakOut);
        Assert.Equal(new TimeOnly(13, 0), row.BreakIn);
        Assert.Equal(new TimeOnly(17, 30), row.TimeOut);
    }

    // ---- date order ------------------------------------------------------

    // A 25 in the first position can only be a day, so the whole file is day-first.
    [Fact]
    public void DayAboveTwelveSettlesTheDateOrderAsDayFirst()
    {
        var result = DtrImportParser.Parse(Csv(
            "Employee No,Date,Time In,Time Out\n" +
            "EMP-0001,03/08/2026,08:00,17:00\n" +
            "EMP-0001,25/08/2026,08:00,17:00\n"));

        Assert.Equal("dd/MM/yyyy", result.DateFormatUsed);
        Assert.False(result.DateOrderIsAmbiguous);
        Assert.Equal(new DateOnly(2026, 8, 3), result.Rows.First().Date);
    }

    [Fact]
    public void DayAboveTwelveInSecondPositionSettlesItAsMonthFirst()
    {
        var result = DtrImportParser.Parse(Csv(
            "Employee No,Date,Time In,Time Out\n" +
            "EMP-0001,08/03/2026,08:00,17:00\n" +
            "EMP-0001,08/25/2026,08:00,17:00\n"));

        Assert.Equal("MM/dd/yyyy", result.DateFormatUsed);
        Assert.False(result.DateOrderIsAmbiguous);
        Assert.Equal(new DateOnly(2026, 8, 3), result.Rows.First().Date);
    }

    // Every date in this file reads both ways. Guessing silently would move a day's
    // pay into another month, so the caller has to be told.
    [Fact]
    public void FullyAmbiguousDatesAreFlagged()
    {
        var result = DtrImportParser.Parse(Csv(
            "Employee No,Date,Time In,Time Out\n" +
            "EMP-0001,03/04/2026,08:00,17:00\n" +
            "EMP-0001,05/06/2026,08:00,17:00\n"));

        Assert.True(result.DateOrderIsAmbiguous);
    }

    // A file where some dates only read one way and others only the other way is
    // internally inconsistent and must not be imported.
    [Fact]
    public void ConflictingDateOrdersAreRejected()
    {
        var result = DtrImportParser.Parse(Csv(
            "Employee No,Date,Time In,Time Out\n" +
            "EMP-0001,25/08/2026,08:00,17:00\n" +
            "EMP-0001,08/25/2026,08:00,17:00\n"));

        Assert.True(result.DateOrderIsAmbiguous);
        Assert.Contains(result.Issues, issue => issue.Problem.Contains("mixes two date formats"));
    }

    [Fact]
    public void IsoDatesAreNeverAmbiguous()
    {
        var result = DtrImportParser.Parse(Csv(
            "Employee No,Date,Time In,Time Out\n" +
            "EMP-0001,2026-03-04,08:00,17:00\n"));

        Assert.False(result.DateOrderIsAmbiguous);
        Assert.Equal(new DateOnly(2026, 3, 4), result.Rows.Single().Date);
    }

    // ---- punch log layout ------------------------------------------------

    [Fact]
    public void GroupsPunchLogIntoDaysUsingFirstAndLastPunch()
    {
        var result = DtrImportParser.Parse(Csv(
            "AC-No,Timestamp\n" +
            "EMP-0001,2026-08-03 08:01\n" +
            "EMP-0001,2026-08-03 17:05\n"));

        Assert.Equal(DtrLayout.PunchLog, result.Layout);

        var row = result.Rows.Single();
        Assert.Equal(new TimeOnly(8, 1), row.TimeIn);
        Assert.Equal(new TimeOnly(17, 5), row.TimeOut);
    }

    // Four punches is the usual in / break out / break in / out pattern, which gives
    // an exact night-differential figure rather than an apportioned one.
    [Fact]
    public void FourPunchesBecomeInBreakOutBreakInOut()
    {
        var result = DtrImportParser.Parse(Csv(
            "AC-No,Timestamp\n" +
            "EMP-0001,2026-08-03 08:00\n" +
            "EMP-0001,2026-08-03 12:00\n" +
            "EMP-0001,2026-08-03 13:00\n" +
            "EMP-0001,2026-08-03 17:00\n"));

        var row = result.Rows.Single();
        Assert.Equal(new TimeOnly(8, 0), row.TimeIn);
        Assert.Equal(new TimeOnly(12, 0), row.BreakOut);
        Assert.Equal(new TimeOnly(13, 0), row.BreakIn);
        Assert.Equal(new TimeOnly(17, 0), row.TimeOut);
    }

    [Fact]
    public void PunchesOutOfOrderAreSortedBeforeGrouping()
    {
        var result = DtrImportParser.Parse(Csv(
            "AC-No,Timestamp\n" +
            "EMP-0001,2026-08-03 17:05\n" +
            "EMP-0001,2026-08-03 08:01\n"));

        var row = result.Rows.Single();
        Assert.Equal(new TimeOnly(8, 1), row.TimeIn);
        Assert.Equal(new TimeOnly(17, 5), row.TimeOut);
    }

    // A lone punch usually means a shift crossed midnight; it must be reported rather
    // than silently producing a day with no time out.
    [Fact]
    public void SinglePunchDayIsReportedAsAnIssue()
    {
        var result = DtrImportParser.Parse(Csv(
            "AC-No,Timestamp\n" +
            "EMP-0001,2026-08-03 22:00\n"));

        Assert.Contains(result.Issues, issue => issue.Problem.Contains("Only one punch"));
        Assert.Null(result.Rows.Single().TimeOut);
    }

    [Fact]
    public void SeparateDateAndTimeColumnsAreTreatedAsAPunchLog()
    {
        var result = DtrImportParser.Parse(Csv(
            "User ID,Date,Time\n" +
            "EMP-0001,2026-08-03,08:00\n" +
            "EMP-0001,2026-08-03,17:00\n"));

        Assert.Equal(DtrLayout.PunchLog, result.Layout);

        var row = result.Rows.Single();
        Assert.Equal(new TimeOnly(8, 0), row.TimeIn);
        Assert.Equal(new TimeOnly(17, 0), row.TimeOut);
    }

    // ---- failure handling ------------------------------------------------

    [Fact]
    public void UnrecognisableHeadersAreRejectedWithGuidance()
    {
        var result = DtrImportParser.Parse(Csv("foo,bar,baz\n1,2,3\n"));

        Assert.Empty(result.Rows);
        Assert.Contains(result.Issues, issue => issue.Field == "headers");
    }

    [Fact]
    public void ExplicitColumnMapOverridesDetection()
    {
        var result = DtrImportParser.Parse(
            Csv("foo,bar,baz,qux\nEMP-0001,2026-08-03,08:00,17:00\n"),
            new DtrColumnMap
            {
                EmployeeColumn = 0,
                DateColumn = 1,
                TimeInColumn = 2,
                TimeOutColumn = 3
            });

        var row = result.Rows.Single();
        Assert.Equal("EMP-0001", row.EmployeeKey);
        Assert.Equal(new TimeOnly(17, 0), row.TimeOut);
    }

    [Fact]
    public void BadTimeIsReportedWithItsLineAndKeepsTheRestOfTheRow()
    {
        var result = DtrImportParser.Parse(Csv(
            "Employee No,Date,Time In,Time Out\n" +
            "EMP-0001,2026-08-03,notatime,17:00\n"));

        var row = result.Rows.Single();
        Assert.Null(row.TimeIn);
        Assert.Equal(new TimeOnly(17, 0), row.TimeOut);

        var issue = Assert.Single(result.Issues);
        Assert.Equal(2, issue.Line);
        Assert.Equal("timeIn", issue.Field);
    }

    [Fact]
    public void BlankAndPlaceholderTimesBecomeNullWithoutAnIssue()
    {
        var result = DtrImportParser.Parse(Csv(
            "Employee No,Date,Time In,Time Out\n" +
            "EMP-0001,2026-08-03,--:--,\n"));

        var row = result.Rows.Single();
        Assert.Null(row.TimeIn);
        Assert.Null(row.TimeOut);
        Assert.Empty(result.Issues);
    }

    [Fact]
    public void RowsWithoutAnEmployeeAreSkippedSilently()
    {
        var result = DtrImportParser.Parse(Csv(
            "Employee No,Date,Time In,Time Out\n" +
            ",2026-08-03,08:00,17:00\n" +
            "EMP-0001,2026-08-03,08:00,17:00\n"));

        Assert.Single(result.Rows);
    }

    [Fact]
    public void EmptyFileIsReportedRatherThanThrowing()
    {
        var result = DtrImportParser.Parse(Csv("Employee No,Date\n"));

        Assert.Empty(result.Rows);
        Assert.Contains(result.Issues, issue => issue.Problem.Contains("no data rows"));
    }
}
