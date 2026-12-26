using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using RemoteJobFinder.Models;

namespace RemoteJobFinder.Services;

public static class InterviewPdf
{
    static InterviewPdf()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static byte[] Generate(InterviewReport r)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(x => x.FontSize(10.5f));

                page.Header().Column(col =>
                {
                    col.Item().Text("Mock Interview Report").FontSize(22).Bold().FontColor(Colors.Blue.Darken3);
                    col.Item().Text($"Role: {r.Role} ({r.Level})").FontColor(Colors.Grey.Darken2);
                    col.Item().Text($"Generated: {r.GeneratedAt.UtcDateTime:yyyy-MM-dd HH:mm} UTC")
                        .FontSize(9).FontColor(Colors.Grey.Medium);
                });

                page.Content().PaddingVertical(12).Column(col =>
                {
                    col.Spacing(10);

                    col.Item().Background(Colors.Grey.Lighten4).Padding(12).Row(row =>
                    {
                        row.ConstantItem(110).Text($"{r.Score}/100").FontSize(22).Bold();
                        row.RelativeItem().Text(r.Summary);
                    });

                    Section(col, "Strengths", r.Strengths);
                    Section(col, "Areas to improve", r.Improvements);

                    col.Item().PaddingTop(6).Text("Question by question").FontSize(14).Bold();

                    foreach (var q in r.Questions)
                    {
                        col.Item().ShowEntire().Border(1).BorderColor(Colors.Grey.Lighten1).Padding(10).Column(qc =>
                        {
                            qc.Spacing(4);
                            qc.Item().Text($"Q{q.Number}. {q.Question}").Bold();
                            qc.Item().Text($"Your answer: {q.Answer}").FontColor(Colors.Grey.Darken2);
                            qc.Item().Text($"Score: {q.Score}/10").SemiBold();
                            qc.Item().Text($"Feedback: {q.Feedback}");
                            if (!string.IsNullOrWhiteSpace(q.Tip))
                                qc.Item().Text($"Tip: {q.Tip}").Italic();
                        });
                    }

                    col.Item().PaddingTop(8)
                        .Text("AI-generated practice feedback. It is a guide, not a hiring decision.")
                        .FontSize(8).FontColor(Colors.Grey.Medium);
                });

                page.Footer().AlignCenter().Text(t =>
                {
                    t.Span("Page ");
                    t.CurrentPageNumber();
                    t.Span(" / ");
                    t.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    private static void Section(ColumnDescriptor col, string title, List<string> items)
    {
        if (items.Count == 0) return;

        col.Item().Column(c =>
        {
            c.Spacing(3);
            c.Item().Text(title).FontSize(14).Bold();
            foreach (var s in items)
                c.Item().Text($"• {s}");
        });
    }
}