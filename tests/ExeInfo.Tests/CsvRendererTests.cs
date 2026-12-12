using ExeInfo.Services;

namespace ExeInfo.Tests;

public sealed class CsvRendererTests
{
    private static InfoTable Imports(params (string Dll, string Function)[] rows)
        => new("Imports", ["DLL", "Function"], rows.Select(r => (IReadOnlyList<string>)[r.Dll, r.Function]).ToList());

    private static InfoTable Hashes(string md5)
        => InfoTable.PropertyValue("Hashes", [("MD5", md5)], "Algorithm");

    [Fact]
    public void A_table_is_a_header_row_then_a_row_for_each_row_with_the_table_name_first()
    {
        var csv = CsvRenderer.ToCsv([new FileReport("a.dll", [Imports(("K.dll", "Exit"), ("U.dll", "Box"))])], includeFile: false, "\n");

        csv.ShouldBe("Table,DLL,Function\nImports,K.dll,Exit\nImports,U.dll,Box\n");
    }

    [Fact]
    public void The_file_is_the_first_column_if_asked_for()
    {
        var csv = CsvRenderer.ToCsv([new FileReport("a.dll", [Imports(("K.dll", "Exit"))])], includeFile: true, "\n");

        csv.ShouldBe("File,Table,DLL,Function\na.dll,Imports,K.dll,Exit\n");
    }

    [Fact]
    public void The_same_table_from_several_files_is_one_block_with_one_header()
    {
        var csv = CsvRenderer.ToCsv(
            [
                new FileReport("a.dll", [Imports(("K.dll", "Exit"))]),
                new FileReport("b.dll", [Imports(("U.dll", "Box"))]),
            ],
            includeFile: true,
            "\n");

        csv.ShouldBe("File,Table,DLL,Function\na.dll,Imports,K.dll,Exit\nb.dll,Imports,U.dll,Box\n");
    }

    [Fact]
    public void Different_tables_are_separate_blocks_with_a_blank_line_between_them_in_order_of_first_appearance()
    {
        var csv = CsvRenderer.ToCsv(
            [
                new FileReport("a.dll", [Imports(("K.dll", "Exit")), Hashes("aa")]),
                new FileReport("b.dll", [Imports(("U.dll", "Box")), Hashes("bb")]),
            ],
            includeFile: true,
            "\n");

        csv.ShouldBe(
            "File,Table,DLL,Function\na.dll,Imports,K.dll,Exit\nb.dll,Imports,U.dll,Box\n" +
            "\n" +
            "File,Table,Algorithm,Value\na.dll,Hashes,MD5,aa\nb.dll,Hashes,MD5,bb\n");
    }

    [Fact]
    public void A_table_with_no_rows_is_just_its_header()
    {
        var csv = CsvRenderer.ToCsv([new FileReport("a.dll", [Imports()])], includeFile: false, "\n");

        csv.ShouldBe("Table,DLL,Function\n");
    }

    [Fact]
    public void Values_that_need_it_are_quoted()
    {
        var csv = CsvRenderer.ToCsv([new FileReport("my, file.dll", [Imports(("a,b", "say \"hi\""))])], includeFile: true, "\n");

        csv.ShouldBe("File,Table,DLL,Function\n\"my, file.dll\",Imports,\"a,b\",\"say \"\"hi\"\"\"\n");
    }

    [Fact]
    public void A_value_from_the_file_that_looks_like_a_formula_is_written_as_text()
    {
        // e.g. a version string, an export name or a resource name - all of which come from the file, and so from anywhere
        var csv = CsvRenderer.ToCsv([new FileReport("=evil.dll", [Imports(("=cmd|' /C calc'!A0", "+SUM(1,2)"))])], includeFile: true, "\n");

        csv.ShouldBe("File,Table,DLL,Function\n\"'=evil.dll\",Imports,\"'=cmd|' /C calc'!A0\",\"'+SUM(1,2)\"\n");
    }

    [Fact]
    public void Nothing_to_write_is_empty()
    {
        CsvRenderer.ToCsv([], includeFile: true).ShouldBeEmpty();
    }

    [Fact]
    public void Tables_with_the_same_name_but_different_columns_are_kept_apart()
    {
        var other = new InfoTable("Imports", ["Library", "Name", "Ordinal"], [["L", "N", "1"]]);

        var csv = CsvRenderer.ToCsv([new FileReport("a.dll", [Imports(("K.dll", "Exit"))]), new FileReport("b.dll", [other])], includeFile: false, "\n");

        csv.ShouldBe("Table,DLL,Function\nImports,K.dll,Exit\n\nTable,Library,Name,Ordinal\nImports,L,N,1\n");
    }
}
