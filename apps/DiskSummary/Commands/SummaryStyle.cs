namespace DiskSummary.Commands;

public enum SummaryStyle
{
    Table,
    Breakdown,
    Barchart
}

public enum SummaryOrderBy
{
    Name,
    TotalSize,
    SizeOnDisk
}
