using System.Globalization;
using System.Text;
using Microsoft.JSInterop;

namespace Restaurant.Web.Services;

internal sealed class ReportCsv
{
    private readonly StringBuilder _content = new("\uFEFF");

    public void AddRow(params object?[] values)
    {
        var fields = values.Select(value => value is string text
            ? $"\"{text.Replace("\"", "\"\"")}\""
            : Convert.ToString(value, CultureInfo.InvariantCulture));

        _content.AppendJoin(',', fields).Append("\r\n");
    }

    public ValueTask DownloadAsync(IJSRuntime js, string reportName, DateTime? from, DateTime? to)
    {
        var start = from?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "BatDauMacDinh";
        var end = to?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "KetThucMacDinh";
        var range = from == null && to == null ? "MacDinh30Ngay" : $"{start}_den_{end}";

        return js.InvokeVoidAsync("downloadFileFromBytes", $"{reportName}_{range}.csv",
            "text/csv;charset=utf-8", Encoding.UTF8.GetBytes(_content.ToString()));
    }
}
