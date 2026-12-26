using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

class MainWindow : Window
{
    readonly TextBox input = new() { Height = 60, Margin = new Thickness(6), TextWrapping = TextWrapping.Wrap,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly TextBlock header = Text("Вставьте строку из /elemsim gear и нажмите «Загрузить»", 16);
    readonly TextBlock result = Text("", 22), category = Text("", 20);
    readonly ListBox equipped = new(), bags = new();
    readonly Button calc = new() { Content = "Рассчитать DPS", Margin = new Thickness(6), IsEnabled = false };
    readonly Dictionary<string, DbItem> db = Data.Read<Dictionary<string, DbItem>>("items.json");
    Dictionary<string, string> stats = new();

    static TextBlock Text(string t, double size) =>
        new() { Text = t, FontSize = size, Margin = new Thickness(6), TextWrapping = TextWrapping.Wrap };

    MainWindow()
    {
        Title = "ElemSim"; Width = 1000; Height = 700;
        var load = new Button { Content = "Загрузить", Margin = new Thickness(6) };
        load.Click += (_, _) => Load();
        calc.Click += async (_, _) => await Calculate();

        var row = new WrapPanel();
        foreach (var x in new UIElement[] { load, calc })
            row.Children.Add(x);

        var top = new StackPanel();
        foreach (var x in new UIElement[] { input, row, category, header, result }) top.Children.Add(x);

        var lists = new Grid();
        AddList(lists, "Надето", equipped);
        AddList(lists, "В сумках", bags);

        var root = new DockPanel();
        DockPanel.SetDock(top, Dock.Top);
        root.Children.Add(top);
        root.Children.Add(lists);
        Content = root;
    }

    static void AddList(Grid grid, string title, ListBox list)
    {
        var panel = new DockPanel { Margin = new Thickness(6) };
        var label = Text(title, 15);
        DockPanel.SetDock(label, Dock.Top);
        panel.Children.Add(label);
        panel.Children.Add(list);
        Grid.SetColumn(panel, grid.ColumnDefinitions.Count);
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.Children.Add(panel);
    }

    void Load()
    {
        calc.IsEnabled = false;
        result.Text = "";
        category.Text = "";
        equipped.Items.Clear();
        bags.Items.Clear();
        try
        {
            using var doc = JsonDocument.Parse(input.Text.Trim());
            var d = doc.RootElement;

            var zodiac = d.TryGetProperty("zodiac", out var z) ? z.GetString() ?? "" : "";
            if (zodiac != "" && !zodiac.Contains("Безликого"))
            {
                header.Text = "Созвездие не Безликого - не сможем помочь, у элема есть только одно играбельное созвездие";
                return;
            }

            // ES1;sp=..;hit=..
            stats = d.GetProperty("stats").GetString()!.Split(';').Skip(1)
                .Select(p => p.Split('=')).ToDictionary(p => p[0], p => p[1]);

            int added = Data.Remember(db, d.GetProperty("items")) + Data.Remember(db, d.GetProperty("bags"));
            Data.Write("items.json", db);

            header.Text = $"{d.GetProperty("name").GetString()}: " +
                string.Join("   ", stats.Select(p => $"{p.Key}={p.Value}")) +
                $"\nСозвездие: {(zodiac == "" ? "не определено, проверка пропущена" : zodiac)}" +
                $"\nВ базе предметов: {db.Count} (новых: {added})";
            category.Text = Category.Describe(double.Parse(stats["sp"]), d.GetProperty("items"));
            Fill(equipped, d.GetProperty("items"));
            Fill(bags, d.GetProperty("bags"));
            calc.IsEnabled = true;
        }
        catch (Exception e) { header.Text = "Не удалось прочитать строку: " + e.Message; }
    }

    static void Fill(ListBox list, JsonElement items)
    {
        foreach (var item in items.EnumerateArray()
                     .OrderBy(i => i.TryGetProperty("slot", out var s) ? s.GetInt32().ToString("D2")
                                   : i.GetProperty("equipLoc").GetString()))
        {
            var tip = string.Join("\n", item.GetProperty("tooltip").EnumerateArray().Select(t => t.GetString()));
            var quality = item.GetProperty("quality").GetInt32();
            list.Items.Add(new ListBoxItem
            {
                Content = $"[{item.GetProperty("ilvl").GetInt32()}] {item.GetProperty("name").GetString()}",
                Foreground = quality >= 5 ? Brushes.DarkOrange : quality == 4 ? Brushes.Purple : Brushes.Black,
                ToolTip = new TextBlock { Text = tip, MaxWidth = 420, TextWrapping = TextWrapping.Wrap }
            });
        }
    }

    async Task Calculate()
    {
        calc.IsEnabled = false;
        result.Text = "Считаю...";
        try
        {
            var line = "ES1;" + string.Join(";", stats.Select(p => $"{p.Key}={p.Value}"));
            var dps = await Task.Run(() => Sim.Dps(line));
            result.Text = $"Средний DPS: {dps:F1}";
        }
        catch (Exception e) { result.Text = e.Message; }
        calc.IsEnabled = true;
    }

    [STAThread]
    static void Main() => new Application().Run(new MainWindow());
}
