using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

class MainWindow : Window
{
    readonly TextBox input = new()
    {
        Height = 44,
        Margin = new Thickness(6),
        TextWrapping = TextWrapping.Wrap,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        Background = Brush("#12161C"),
        Foreground = Brushes.White,
        BorderBrush = Brush("#3A424D")
    };

    readonly TextBlock header = Text("Вставьте строку из /elemsim gear и нажмите «Загрузить»", 12, "#9AA4B2");
    readonly TextBlock result = Text("", 20, "#FFD100"), category = Text("", 14, "#FFD100");
    readonly ListBox resultsList = new()
    {
        Height = 120,
        Margin = new Thickness(6),
        Background = Brush("#12161C"),
        Foreground = Brushes.White,
        BorderBrush = Brush("#3A424D")
    };

    readonly Button calc = new()
    {
        Content = "Рассчитать DPS",
        Margin = new Thickness(6, 4, 6, 4),
        Padding = new Thickness(12, 4, 12, 4),
        Background = Brush("#242B35"),
        Foreground = Brushes.White,
        BorderBrush = Brush("#4A5563"),
        IsEnabled = false
    };

    readonly Dictionary<string, DbItem> db = Data.Read<Dictionary<string, DbItem>>("items.json");
    Dictionary<string, string> stats = new();
    string charName = "", zodiacText = "";

    readonly Dictionary<string, Border> slotBorders = new();
    readonly Dictionary<string, TextBlock> slotTexts = new();
    readonly Dictionary<string, Image> slotImages = new();
    readonly Dictionary<string, TextBlock> slotSubTexts = new();
    readonly Dictionary<string, StackPanel> slotBadges = new();

    readonly Dictionary<string, ItemOption> equippedBySlot = new();
    readonly ObservableCollection<ItemOption> bagItems = new();

    readonly StackPanel slotGroupsPanel = new() { Margin = new Thickness(6) };

    readonly Dictionary<string, string> slotTitles = new()
    {
        ["Head"] = "Голова", ["Neck"] = "Шея", ["Shoulder"] = "Плечи", ["Back"] = "Спина",
        ["Chest"] = "Грудь", ["Shirt"] = "Рубашка", ["Tabard"] = "Накидка",
        ["Wrist"] = "Запястья", ["Hands"] = "Кисти рук", ["Waist"] = "Пояс",
        ["Legs"] = "Ноги", ["Feet"] = "Ступни",
        ["Finger1"] = "Кольцо 1", ["Finger2"] = "Кольцо 2",
        ["Trinket1"] = "Аксессуар 1", ["Trinket2"] = "Аксессуар 2",
        ["MainHand"] = "Правая рука", ["OffHand"] = "Левая рука", ["Relic"] = "Реликвия"
    };

    readonly StackPanel statsPanel = new()
    {
        Orientation = Orientation.Vertical,
        HorizontalAlignment = HorizontalAlignment.Center,
        Margin = new Thickness(6, 4, 6, 4),
        Visibility = Visibility.Visible
    };

    readonly TextBlock avgIlvlText = Text("", 16, "#FFD100", true);
    TextBlock charVisualText = new();

    public static SolidColorBrush Brush(string hex)
    {
        var c = (Color)ColorConverter.ConvertFromString(hex);
        return new SolidColorBrush(c);
    }

    static TextBlock Text(string t, double size, string color = "#FFFFFF", bool bold = false) => new()
    {
        Text = t,
        FontSize = size,
        Foreground = Brush(color),
        FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
        Margin = new Thickness(4, 2, 4, 2),
        TextWrapping = TextWrapping.Wrap
    };

    public static Brush QualityBrush(int quality) => quality switch
    {
        >= 5 => Brush("#FF8000"),
        4 => Brush("#A335EE"),
        3 => Brush("#0070DD"),
        2 => Brush("#1EFF00"),
        _ => Brush("#FFFFFF")
    };

    MainWindow()
    {
        Title = "ElemSim — Слабо";
        Width = 1180;
        Height = 860;
        Background = Brush("#0A0D12");

        var load = new Button
        {
            Content = "Загрузить",
            Margin = new Thickness(6, 4, 6, 4),
            Padding = new Thickness(12, 4, 12, 4),
            Background = Brush("#242B35"),
            Foreground = Brushes.White,
            BorderBrush = Brush("#4A5563")
        };
        load.Click += (_, _) => Load();
        calc.Click += async (_, _) => await Calculate();

        var topButtons = new StackPanel { Orientation = Orientation.Horizontal };
        topButtons.Children.Add(load);
        topButtons.Children.Add(calc);

        var inputRow = new Grid();
        inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(input, 0);
        Grid.SetColumn(topButtons, 1);
        inputRow.Children.Add(input);
        inputRow.Children.Add(topButtons);

        var top = new StackPanel { Background = Brush("#0F1318") };
        top.Children.Add(inputRow);
        top.Children.Add(header);
        top.Children.Add(category);
        top.Children.Add(result);
        top.Children.Add(new TextBlock { Text = "Результаты симуляции:", Foreground = Brushes.White, Margin = new Thickness(6, 4, 6, 0) });
        top.Children.Add(resultsList);

        var sheet = new Border
        {
            Margin = new Thickness(8),
            MinHeight = 650,
            CornerRadius = new CornerRadius(6),
            BorderBrush = Brush("#2A3038"),
            BorderThickness = new Thickness(1),
            Background = new LinearGradientBrush(
                new GradientStopCollection
                {
                    new GradientStop((Color)ColorConverter.ConvertFromString("#3A1E14"), 0.0),
                    new GradientStop((Color)ColorConverter.ConvertFromString("#1A1418"), 0.35),
                    new GradientStop((Color)ColorConverter.ConvertFromString("#0E1016"), 1.0)
                },
                new Point(0.5, 0), new Point(0.5, 1))
        };

        var sheetGrid = new Grid { Margin = new Thickness(12) };
        sheetGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        sheetGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        sheetGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var leftSlots = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 8, 8, 8) };
        foreach (var s in new[] { "Head", "Neck", "Shoulder", "Back", "Chest", "Shirt", "Tabard", "Wrist" })
            leftSlots.Children.Add(CreateSlot(s));

        var rightSlots = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 8, 0, 8) };
        foreach (var s in new[] { "Hands", "Waist", "Legs", "Feet", "Finger1", "Finger2", "Trinket1", "Trinket2" })
            rightSlots.Children.Add(CreateSlot(s));

        var centerPanel = new Grid { Margin = new Thickness(14, 0, 14, 0) };
        centerPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star), MinHeight = 180 });
        centerPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        centerPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        centerPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        centerPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        centerPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var charArea = new Border
        {
            Margin = new Thickness(0, 8, 0, 8),
            MinHeight = 180,
            CornerRadius = new CornerRadius(8),
            Background = new RadialGradientBrush(
                (Color)ColorConverter.ConvertFromString("#352018"),
                (Color)ColorConverter.ConvertFromString("#0D0F14"))
        };
        charVisualText = new TextBlock
        {
            Foreground = Brush("#E8D8B8"),
            FontSize = 22,
            FontWeight = FontWeights.Bold,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Text = ""
        };
        charArea.Child = charVisualText;
        Grid.SetRow(charArea, 0);

        var ilvlRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 4)
        };
        ilvlRow.Children.Add(avgIlvlText);
        Grid.SetRow(ilvlRow, 1);

        var caption = new TextBlock
        {
            Text = "Приблизительные значения по экипировке и пассивным талантам, без временных баффов и срабатываний.",
            Foreground = Brush("#9AA4B2"),
            FontSize = 12,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(4, 2, 4, 6),
            TextWrapping = TextWrapping.Wrap
        };
        Grid.SetRow(caption, 2);

        var toggleStats = new Button
        {
            Content = "Характеристики ▼",
            Padding = new Thickness(16, 5, 16, 5),
            Margin = new Thickness(4),
            Background = Brush("#1A2029"),
            Foreground = Brushes.White,
            BorderBrush = Brush("#3A4452"),
            FontSize = 13
        };
        toggleStats.Click += (_, _) =>
        {
            statsPanel.Visibility = statsPanel.Visibility == Visibility.Visible
                ? Visibility.Collapsed : Visibility.Visible;
        };

        var btnRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 4)
        };
        btnRow.Children.Add(toggleStats);
        var gearBtn = new Button
        {
            Content = "⚙",
            Padding = new Thickness(8, 5, 8, 5),
            Margin = new Thickness(4),
            Background = Brush("#1A2029"),
            Foreground = Brush("#C8D0D8"),
            BorderBrush = Brush("#3A4452"),
            FontSize = 13
        };
        btnRow.Children.Add(gearBtn);
        Grid.SetRow(btnRow, 3);

        Grid.SetRow(statsPanel, 4);

        var weaponRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 6, 0, 4)
        };
        weaponRow.Children.Add(CreateSlot("MainHand"));
        weaponRow.Children.Add(CreateSlot("OffHand"));
        weaponRow.Children.Add(CreateSlot("Relic"));
        Grid.SetRow(weaponRow, 5);

        centerPanel.Children.Add(charArea);
        centerPanel.Children.Add(ilvlRow);
        centerPanel.Children.Add(caption);
        centerPanel.Children.Add(btnRow);
        centerPanel.Children.Add(statsPanel);
        centerPanel.Children.Add(weaponRow);

        Grid.SetColumn(leftSlots, 0);
        Grid.SetColumn(centerPanel, 1);
        Grid.SetColumn(rightSlots, 2);

        sheetGrid.Children.Add(leftSlots);
        sheetGrid.Children.Add(centerPanel);
        sheetGrid.Children.Add(rightSlots);
        sheet.Child = sheetGrid;

        var slotBorder = new Border
        {
            Margin = new Thickness(8, 0, 8, 8),
            Background = Brush("#0F1318"),
            BorderBrush = Brush("#2A3038"),
            BorderThickness = new Thickness(1),
            Child = slotGroupsPanel
        };

        var mainPanel = new StackPanel();
        mainPanel.Children.Add(top);
        mainPanel.Children.Add(sheet);
        mainPanel.Children.Add(slotBorder);

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = mainPanel
        };

        Content = scroll;
    }

    Border CreateSlot(string slotKey)
    {
        const double size = 72;

        var badgePanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 2, 2)
        };

        var text = new TextBlock
        {
            Text = slotTitles[slotKey],
            FontSize = 10,
            Foreground = Brush("#6C7785"),
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        var image = new Image { Stretch = Stretch.UniformToFill, Visibility = Visibility.Visible };

        var subText = new TextBlock
        {
            Text = "",
            FontSize = 9,
            Foreground = Brush("#FFD100"),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 2)
        };

        var grid = new Grid();
        grid.Children.Add(image);
        grid.Children.Add(text);
        grid.Children.Add(subText);
        grid.Children.Add(badgePanel);

        var border = new Border
        {
            Width = size,
            Height = size,
            Margin = new Thickness(3),
            Background = Brush("#151A21"),
            BorderBrush = Brush("#39424F"),
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(4),
            Child = grid,
            ToolTip = new ToolTip
            {
                Content = $"Слот: {slotTitles[slotKey]} (пусто)",
                Background = Brush("#0C0C10"),
                Foreground = Brushes.White,
                BorderBrush = Brush("#555"),
                BorderThickness = new Thickness(1)
            }
        };

        slotBorders[slotKey] = border;
        slotTexts[slotKey] = text;
        slotImages[slotKey] = image;
        slotSubTexts[slotKey] = subText;
        slotBadges[slotKey] = badgePanel;
        return border;
    }

    void ResetSlots()
    {
        foreach (var kv in slotBorders)
        {
            string key = kv.Key;
            var border = kv.Value;
            border.BorderBrush = Brush("#39424F");
            border.Background = Brush("#151A21");
            slotTexts[key].Text = slotTitles[key];
            slotTexts[key].Foreground = Brush("#6C7785");
            slotTexts[key].FontSize = 10;
            slotTexts[key].FontWeight = FontWeights.Normal;
            slotTexts[key].Visibility = Visibility.Visible;
            slotImages[key].Source = null;
            slotSubTexts[key].Text = "";
            slotBadges[key].Children.Clear();
            border.ToolTip = new ToolTip
            {
                Content = $"Слот: {slotTitles[key]} (пусто)",
                Background = Brush("#0C0C10"),
                Foreground = Brushes.White
            };
        }
    }

    void Load()
    {
        calc.IsEnabled = false;
        result.Text = "";
        category.Text = "";
        bagItems.Clear();
        equippedBySlot.Clear();
        slotGroupsPanel.Children.Clear();
        ResetSlots();
        avgIlvlText.Text = "";
        resultsList.Items.Clear();

        try
        {
            using var doc = JsonDocument.Parse(input.Text.Trim());
            var d = doc.RootElement;

            zodiacText = d.TryGetProperty("zodiac", out var z) ? z.GetString() ?? "" : "";
            if (zodiacText != "" && !zodiacText.Contains("Безликого"))
            {
                header.Text = "Созвездие не Безликого — у элема есть только Созвездие Безликого.";
                return;
            }

            charName = d.TryGetProperty("name", out var n) ? n.GetString() ?? "Слабо" : "Слабо";
            charVisualText.Text = "";

            stats = d.GetProperty("stats").GetString()!.Split(';').Skip(1)
                .Select(p => p.Split('='))
                .ToDictionary(p => p[0], p => p[1]);

            int added = Data.Remember(db, d.GetProperty("items")) + Data.Remember(db, d.GetProperty("bags"));
            Data.Write("items.json", db);

            header.Text =
                $"{charName}: " +
                string.Join(" ", stats.Select(p => $"{p.Key}={p.Value}")) +
                $"\nСозвездие: {(zodiacText == "" ? "не определено" : zodiacText)}" +
                $"   В базе предметов: {db.Count} (новых: {added})";

            category.Text = Category.Describe(double.Parse(stats["sp"]), d.GetProperty("items"));

            FillSlotsFromJson(d.GetProperty("items"));
            if (d.TryGetProperty("bags", out var bagsEl) && bagsEl.ValueKind == JsonValueKind.Array)
                FillBagItems(bagsEl);
            else
                resultsList.Items.Add("В JSON нет массива bags — проверьте вывод /elemsim gear (возможно, обрезалось в чате).");

            BuildSlotGroups();
            UpdateStatsPanel();
            UpdateAverageIlvl(d.GetProperty("items"));

            calc.IsEnabled = true;
        }
        catch (Exception e)
        {
            header.Text = "Не удалось прочитать строку: " + e.Message;
        }
    }

    void BuildSlotGroups()
    {
        slotGroupsPanel.Children.Clear();

        foreach (var slotKey in slotTitles.Keys)
        {
            if (slotKey == "MainHand" || slotKey == "OffHand" || slotKey == "Trinket1" || slotKey == "Trinket2")
                continue;

            var equippedItem = equippedBySlot.TryGetValue(slotKey, out var eq) ? eq : null;
            var candidates = bagItems.Where(b => b.PossibleSlotKeys.Contains(slotKey)).ToList();
            if (equippedItem == null && candidates.Count == 0) continue;

            var group = new StackPanel { Margin = new Thickness(0, 4, 0, 8) };
            group.Children.Add(new TextBlock
            {
                Text = slotTitles[slotKey],
                Foreground = Brush("#C8D0D8"),
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 2)
            });

            if (equippedItem != null)
            {
                group.Children.Add(new CheckBox
                {
                    Content = $"[{equippedItem.Ilvl}] {equippedItem.Name}",
                    IsChecked = true,
                    IsEnabled = false,
                    Foreground = QualityBrush(equippedItem.Quality),
                    Margin = new Thickness(4, 2, 0, 2)
                });
            }

            foreach (var b in candidates)
            {
                var cb = new CheckBox
                {
                    Content = $"[{b.Ilvl}] {b.Name}",
                    Foreground = QualityBrush(b.Quality),
                    Margin = new Thickness(16, 2, 0, 2)
                };
                cb.SetBinding(CheckBox.IsCheckedProperty, new Binding("IsChecked") { Source = b, Mode = BindingMode.TwoWay });
                group.Children.Add(cb);
            }

            slotGroupsPanel.Children.Add(group);
        }

        BuildWeaponGroup();
        BuildTrinketGroup();
    }

    void BuildWeaponGroup()
    {
        var equippedMH = equippedBySlot.TryGetValue("MainHand", out var mh) ? mh : null;
        var equippedOH = equippedBySlot.TryGetValue("OffHand", out var oh) ? oh : null;
        var bagWeapons = bagItems.Where(b =>
            b.PossibleSlotKeys.Contains("MainHand") || b.PossibleSlotKeys.Contains("OffHand")).ToList();

        if (equippedMH == null && equippedOH == null && bagWeapons.Count == 0) return;

        var group = new StackPanel { Margin = new Thickness(0, 4, 0, 8) };
        group.Children.Add(new TextBlock
        {
            Text = "Оружие",
            Foreground = Brush("#C8D0D8"),
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 2)
        });

        group.Children.Add(new TextBlock
        {
            Text = "Отметьте предметы из сумок. Посох автоматически снимает левую руку; одноручное комбинируется с отмеченными/надетой левой рукой.",
            Foreground = Brush("#9AA4B2"),
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(4, 0, 0, 4)
        });

        if (equippedMH != null)
        {
            string tag = equippedMH.IsTwoHanded ? " [Двуручное]" : " [Одноручное]";
            group.Children.Add(new CheckBox
            {
                Content = $"[{equippedMH.Ilvl}] {equippedMH.Name}{tag}",
                IsChecked = true,
                IsEnabled = false,
                Foreground = QualityBrush(equippedMH.Quality),
                Margin = new Thickness(4, 2, 0, 2)
            });
        }

        if (equippedOH != null)
        {
            group.Children.Add(new CheckBox
            {
                Content = $"[{equippedOH.Ilvl}] {equippedOH.Name} [Левая рука]",
                IsChecked = true,
                IsEnabled = false,
                Foreground = QualityBrush(equippedOH.Quality),
                Margin = new Thickness(4, 2, 0, 2)
            });
        }

        foreach (var b in bagWeapons)
        {
            string tag = b.IsTwoHanded ? " [Двуручное]" : b.IsOffHand ? " [Левая рука]" : " [Одноручное]";
            var cb = new CheckBox
            {
                Content = $"[{b.Ilvl}] {b.Name}{tag}",
                Foreground = QualityBrush(b.Quality),
                Margin = new Thickness(16, 2, 0, 2)
            };
            cb.SetBinding(CheckBox.IsCheckedProperty, new Binding("IsChecked") { Source = b, Mode = BindingMode.TwoWay });
            group.Children.Add(cb);
        }

        slotGroupsPanel.Children.Add(group);
    }

    void BuildTrinketGroup()
    {
        var equippedT1 = equippedBySlot.TryGetValue("Trinket1", out var t1) ? t1 : null;
        var equippedT2 = equippedBySlot.TryGetValue("Trinket2", out var t2) ? t2 : null;
        var bagTrinkets = bagItems.Where(b => b.PossibleSlotKeys.Contains("Trinket1")).ToList();

        if (equippedT1 == null && equippedT2 == null && bagTrinkets.Count == 0) return;

        var group = new StackPanel { Margin = new Thickness(0, 4, 0, 8) };
        group.Children.Add(new TextBlock
        {
            Text = "Аксессуары (перебираются все пары)",
            Foreground = Brush("#C8D0D8"),
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 2)
        });

        group.Children.Add(new TextBlock
        {
            Text = "Отметьте тринкеты из сумок — сим проверит все возможные пары вместе с надетым.",
            Foreground = Brush("#9AA4B2"),
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(4, 0, 0, 4)
        });

        if (equippedT1 != null)
        {
            group.Children.Add(new CheckBox
            {
                Content = $"[{equippedT1.Ilvl}] {equippedT1.Name} (надет)",
                IsChecked = true,
                IsEnabled = false,
                Foreground = QualityBrush(equippedT1.Quality),
                Margin = new Thickness(4, 2, 0, 2)
            });
        }
        if (equippedT2 != null)
        {
            group.Children.Add(new CheckBox
            {
                Content = $"[{equippedT2.Ilvl}] {equippedT2.Name} (надет)",
                IsChecked = true,
                IsEnabled = false,
                Foreground = QualityBrush(equippedT2.Quality),
                Margin = new Thickness(4, 2, 0, 2)
            });
        }

        foreach (var b in bagTrinkets)
        {
            var cb = new CheckBox
            {
                Content = $"[{b.Ilvl}] {b.Name}",
                Foreground = QualityBrush(b.Quality),
                Margin = new Thickness(16, 2, 0, 2)
            };
            cb.SetBinding(CheckBox.IsCheckedProperty, new Binding("IsChecked") { Source = b, Mode = BindingMode.TwoWay });
            group.Children.Add(cb);
        }

        slotGroupsPanel.Children.Add(group);
    }

    void UpdateAverageIlvl(JsonElement items)
    {
        var ilvls = new List<int>();
        foreach (var item in items.EnumerateArray())
        {
            if (item.TryGetProperty("ilvl", out var il) && il.ValueKind == JsonValueKind.Number)
                ilvls.Add(il.GetInt32());
        }
        avgIlvlText.Text = ilvls.Count > 0 ? $"Средний ILVL: {ilvls.Average():F0}" : "Средний ILVL: —";
    }

    void UpdateStatsPanel()
    {
        statsPanel.Children.Clear();
        if (stats.Count == 0) return;

        foreach (var key in new[] { "sp", "hit", "crit", "haste", "int" })
        {
            if (!stats.TryGetValue(key, out var val)) continue;
            string label = key switch
            {
                "sp" => "СПД", "hit" => "Меткость", "crit" => "Крит",
                "haste" => "Скорость", "int" => "Инт", _ => key
            };
            statsPanel.Children.Add(new TextBlock
            {
                Text = $"{label}: {val}",
                Foreground = Brush("#E8D8B8"),
                FontSize = 16,
                Margin = new Thickness(4, 2, 4, 2)
            });
        }
    }

    static List<string> GetTooltipLines(JsonElement item)
    {
        var lines = new List<string>();
        if (item.TryGetProperty("tooltip", out var tp) && tp.ValueKind == JsonValueKind.Array)
        {
            foreach (var line in tp.EnumerateArray())
            {
                string l = line.GetString() ?? "";
                if (!string.IsNullOrWhiteSpace(l)) lines.Add(l);
            }
        }
        if (item.TryGetProperty("enchant", out var ench) && ench.ValueKind == JsonValueKind.String)
        {
            string e = ench.GetString() ?? "";
            if (!string.IsNullOrWhiteSpace(e)) lines.Add(e);
        }
        return lines;
    }

    static (bool is2H, bool is1H, bool isOH) ClassifyWeapon(string equipLoc, int slotNum, List<string> lines)
    {
        string loc = equipLoc.ToLowerInvariant();
        string all = (loc + " " + string.Join(" ", lines)).ToLowerInvariant();

        bool is2H = loc.Contains("2hweapon") || loc.Contains("two-hand") || loc.Contains("two hand") ||
                    loc.Contains("посох") || loc.Contains("staff") ||
                    all.Contains("двуруч") || all.Contains("посох") || all.Contains("staff");

        bool isOH = !is2H && (loc.Contains("shield") || loc.Contains("holdable") ||
                              loc.Contains("weaponoffhand") || loc.Contains("offhand") ||
                              loc.Contains("off-hand") || loc.Contains("левая рука") ||
                              loc.Contains("щит") || loc.Contains("left hand") ||
                              all.Contains("левая рука") ||
                              slotNum == 17);

        bool is1H = !is2H && !isOH && (loc.Contains("weaponmainhand") || loc.Contains("weapon") ||
                                       loc.Contains("правая рука") || loc.Contains("mainhand") ||
                                       loc.Contains("main hand") || loc.Contains("одноруч") ||
                                       loc.Contains("one-hand") ||
                                       all.Contains("правая рука") || all.Contains("одноруч") ||
                                       slotNum == 16);
        return (is2H, is1H, isOH);
    }

    void FillSlotsFromJson(JsonElement items)
    {
        var usedFingers = 0;
        var usedTrinkets = 0;

        foreach (var item in items.EnumerateArray())
        {
            string equipLoc = item.TryGetProperty("equipLoc", out var el) && el.ValueKind == JsonValueKind.String
                ? el.GetString() ?? "" : "";
            int slotNum = item.TryGetProperty("slot", out var sp) && sp.ValueKind == JsonValueKind.Number
                ? sp.GetInt32() : -1;

            var lines = GetTooltipLines(item);
            var (is2H, is1H, isOH) = ClassifyWeapon(equipLoc, slotNum, lines);

            string key;
            if (is2H || is1H) key = "MainHand";
            else if (isOH) key = "OffHand";
            else key = ResolveSlotKey(equipLoc, slotNum, ref usedFingers, ref usedTrinkets);

            if (key == null || !slotBorders.ContainsKey(key)) continue;

            var border = slotBorders[key];
            var text = slotTexts[key];
            var image = slotImages[key];
            var sub = slotSubTexts[key];
            var badges = slotBadges[key];

            string name = item.TryGetProperty("name", out var nm) ? nm.GetString() ?? "" : "";
            int quality = item.TryGetProperty("quality", out var q) && q.ValueKind == JsonValueKind.Number ? q.GetInt32() : 2;
            int ilvl = item.TryGetProperty("ilvl", out var il) && il.ValueKind == JsonValueKind.Number ? il.GetInt32() : 0;

            border.BorderBrush = QualityBrush(quality);
            border.Background = Brush("#1B212B");

            string iconName = item.TryGetProperty("icon", out var ic) && ic.ValueKind == JsonValueKind.String ? ic.GetString() : null;
            if (!string.IsNullOrEmpty(iconName))
            {
                try
                {
                    image.Source = new BitmapImage(new Uri($"https://cdn.scourge.tech/icons/{iconName}.png"));
                    image.Visibility = Visibility.Visible;
                    text.Visibility = Visibility.Collapsed;
                }
                catch
                {
                    image.Source = null;
                    image.Visibility = Visibility.Collapsed;
                    text.Visibility = Visibility.Visible;
                }
            }

            string shortName = name.Length > 14 ? name.Substring(0, 13) + "…" : name;
            text.Text = shortName;
            text.Foreground = QualityBrush(quality);
            text.FontSize = 10;
            text.FontWeight = FontWeights.Bold;
            sub.Text = ilvl > 0 ? $"iLvl {ilvl}" : "";

            bool hasEnchant = false, hasGem = false;
            foreach (var l in lines)
            {
                string lower = l.ToLowerInvariant();
                if (lower.Contains("зачаровано") || lower.Contains("чары") || lower.Contains("наложение")) hasEnchant = true;
                if (lower.Contains("самоцвет") || lower.Contains("камень") || lower.Contains("гнездо") ||
                    lower.Contains("бонус") || l.StartsWith("◇") || l.StartsWith("◆")) hasGem = true;
            }

            badges.Children.Clear();
            if (hasEnchant) badges.Children.Add(new Border { Width = 8, Height = 8, Background = Brush("#FFB000"), BorderBrush = Brush("#000"), BorderThickness = new Thickness(1), Margin = new Thickness(1, 0, 0, 0), CornerRadius = new CornerRadius(1) });
            if (hasGem) badges.Children.Add(new Border { Width = 8, Height = 8, Background = Brush("#FF4040"), BorderBrush = Brush("#000"), BorderThickness = new Thickness(1), Margin = new Thickness(1, 0, 0, 0), CornerRadius = new CornerRadius(1) });

            border.ToolTip = BuildItemTooltip(item, name, quality, ilvl, equipLoc, lines);

            var opt = new ItemOption
            {
                Name = name,
                Ilvl = ilvl,
                Quality = quality,
                SlotKey = key,
                PossibleSlotKeys = new List<string> { key },
                Stats = ParseItemStats(lines),
                IsSelectable = false,
                IsChecked = true,
                IsTwoHanded = is2H,
                IsOneHanded = is1H,
                IsOffHand = isOH
            };
            equippedBySlot[key] = opt;
        }
    }

    void FillBagItems(JsonElement bags)
    {
        foreach (var item in bags.EnumerateArray())
        {
            string name = item.TryGetProperty("name", out var nm) ? nm.GetString() ?? "" : "";
            int quality = item.TryGetProperty("quality", out var q) && q.ValueKind == JsonValueKind.Number ? q.GetInt32() : 2;
            int ilvl = item.TryGetProperty("ilvl", out var il) && il.ValueKind == JsonValueKind.Number ? il.GetInt32() : 0;
            string equipLoc = item.TryGetProperty("equipLoc", out var el) && el.ValueKind == JsonValueKind.String ? el.GetString() ?? "" : "";
            int slotNum = item.TryGetProperty("slot", out var sp) && sp.ValueKind == JsonValueKind.Number ? sp.GetInt32() : -1;

            var lines = GetTooltipLines(item);
            var (is2H, is1H, isOH) = ClassifyWeapon(equipLoc, slotNum, lines);
            string cat = GetSlotCategory(equipLoc, slotNum, is2H, is1H, isOH);

            List<string> possible = cat switch
            {
                "Finger" => new List<string> { "Finger1", "Finger2" },
                "Trinket" => new List<string> { "Trinket1", "Trinket2" },
                "" => new List<string>(),
                _ => new List<string> { cat }
            };
            if (possible.Count == 0) continue;

            var opt = new ItemOption
            {
                Name = name,
                Ilvl = ilvl,
                Quality = quality,
                SlotKey = possible.First(),
                PossibleSlotKeys = possible,
                Stats = ParseItemStats(lines),
                IsSelectable = true,
                IsChecked = false,
                IsTwoHanded = is2H,
                IsOneHanded = is1H,
                IsOffHand = isOH
            };
            bagItems.Add(opt);
        }
    }

    string GetSlotCategory(string equipLoc, int slotNum, bool is2H, bool is1H, bool isOH)
    {
        string loc = equipLoc.ToLowerInvariant();

        if (is2H || is1H) return "MainHand";
        if (isOH) return "OffHand";

        if (loc.Contains("голова") || loc.Contains("head")) return "Head";
        if (loc.Contains("шея") || loc.Contains("neck")) return "Neck";
        if (loc.Contains("плеч") || loc.Contains("shoulder")) return "Shoulder";
        if (loc.Contains("спина") || loc.Contains("плащ") || loc.Contains("back") || loc.Contains("cloak")) return "Back";
        if (loc.Contains("грудь") || loc.Contains("chest") || loc.Contains("robe")) return "Chest";
        if (loc.Contains("рубашка") || loc.Contains("shirt") || loc.Contains("body")) return "Shirt";
        if (loc.Contains("накидка") || loc.Contains("tabard")) return "Tabard";
        if (loc.Contains("запяст") || loc.Contains("wrist")) return "Wrist";
        if (loc.Contains("кисти") || loc.Contains("перчат") || loc.Contains("hands") || loc.Contains("hand")) return "Hands";
        if (loc.Contains("пояс") || loc.Contains("waist")) return "Waist";
        if (loc.Contains("ноги") || loc.Contains("legs")) return "Legs";
        if (loc.Contains("ступн") || loc.Contains("обув") || loc.Contains("feet")) return "Feet";
        if (loc.Contains("палец") || loc.Contains("кольц") || loc.Contains("finger")) return "Finger";
        if (loc.Contains("аксессуар") || loc.Contains("trinket")) return "Trinket";
        if (loc.Contains("реликвия") || loc.Contains("тотем") || loc.Contains("дальний") || loc.Contains("relic") || loc.Contains("ranged")) return "Relic";

        return slotNum switch
        {
            1 => "Head", 2 => "Neck", 3 => "Shoulder", 4 => "Shirt", 5 => "Chest",
            6 => "Waist", 7 => "Legs", 8 => "Feet", 9 => "Wrist", 10 => "Hands",
            11 or 12 => "Finger", 13 or 14 => "Trinket", 15 => "Back",
            16 => "MainHand", 17 => "OffHand", 18 => "Relic", 19 => "Tabard",
            _ => ""
        };
    }

    Dictionary<string, double> ParseItemStats(List<string> lines)
    {
        var res = new Dictionary<string, double> { ["sp"] = 0, ["int"] = 0, ["crit"] = 0, ["hit"] = 0, ["haste"] = 0 };

        foreach (var line in lines)
        {
            var m = Regex.Match(line, @"\+\s*(\d+)\s*к\s*силе заклинаний", RegexOptions.IgnoreCase);
            if (m.Success) res["sp"] += double.Parse(m.Groups[1].Value);
            m = Regex.Match(line, @"\+\s*(\d+)\s*к\s*интеллекту", RegexOptions.IgnoreCase);
            if (m.Success) res["int"] += double.Parse(m.Groups[1].Value);
            m = Regex.Match(line, @"\+\s*(\d+)\s*к\s*рейтингу критического удара", RegexOptions.IgnoreCase);
            if (m.Success) res["crit"] += double.Parse(m.Groups[1].Value);
            m = Regex.Match(line, @"\+\s*(\d+)\s*к\s*критическому удару", RegexOptions.IgnoreCase);
            if (m.Success) res["crit"] += double.Parse(m.Groups[1].Value);
            m = Regex.Match(line, @"\+\s*(\d+)\s*к\s*рейтингу меткости", RegexOptions.IgnoreCase);
            if (m.Success) res["hit"] += double.Parse(m.Groups[1].Value);
            m = Regex.Match(line, @"\+\s*(\d+)\s*к\s*скорости", RegexOptions.IgnoreCase);
            if (m.Success) res["haste"] += double.Parse(m.Groups[1].Value);
            m = Regex.Match(line, @"сила заклинаний\s*\+(\d+)", RegexOptions.IgnoreCase);
            if (m.Success) res["sp"] += double.Parse(m.Groups[1].Value);
            m = Regex.Match(line, @"интеллект\s*\+(\d+)", RegexOptions.IgnoreCase);
            if (m.Success) res["int"] += double.Parse(m.Groups[1].Value);
            m = Regex.Match(line, @"рейтинг критического удара\s*\+(\d+)", RegexOptions.IgnoreCase);
            if (m.Success) res["crit"] += double.Parse(m.Groups[1].Value);
            m = Regex.Match(line, @"рейтинг меткости\s*\+(\d+)", RegexOptions.IgnoreCase);
            if (m.Success) res["hit"] += double.Parse(m.Groups[1].Value);
            m = Regex.Match(line, @"скорость\s*\+(\d+)", RegexOptions.IgnoreCase);
            if (m.Success) res["haste"] += double.Parse(m.Groups[1].Value);
            m = Regex.Match(line, @"увеличивает силу заклинаний на\s*(\d+)", RegexOptions.IgnoreCase);
            if (m.Success) res["sp"] += double.Parse(m.Groups[1].Value);
        }
        return res;
    }

    string ResolveSlotKey(string equipLoc, int slotNum, ref int usedFingers, ref int usedTrinkets)
    {
        string loc = equipLoc.ToLowerInvariant();
        if (loc.Contains("голова") || loc.Contains("head")) return "Head";
        if (loc.Contains("шея") || loc.Contains("neck")) return "Neck";
        if (loc.Contains("плеч") || loc.Contains("shoulder")) return "Shoulder";
        if (loc.Contains("спина") || loc.Contains("плащ") || loc.Contains("back") || loc.Contains("cloak")) return "Back";
        if (loc.Contains("грудь") || loc.Contains("chest") || loc.Contains("robe")) return "Chest";
        if (loc.Contains("рубашка") || loc.Contains("shirt") || loc.Contains("body")) return "Shirt";
        if (loc.Contains("накидка") || loc.Contains("tabard")) return "Tabard";
        if (loc.Contains("запяст") || loc.Contains("wrist")) return "Wrist";
        if (loc.Contains("кисти") || loc.Contains("перчат") || loc.Contains("hands") || loc.Contains("hand")) return "Hands";
        if (loc.Contains("пояс") || loc.Contains("waist")) return "Waist";
        if (loc.Contains("ноги") || loc.Contains("legs")) return "Legs";
        if (loc.Contains("ступн") || loc.Contains("обув") || loc.Contains("feet")) return "Feet";
        if (loc.Contains("палец") || loc.Contains("кольц") || loc.Contains("finger")) { usedFingers++; return usedFingers <= 1 ? "Finger1" : "Finger2"; }
        if (loc.Contains("аксессуар") || loc.Contains("trinket")) { usedTrinkets++; return usedTrinkets <= 1 ? "Trinket1" : "Trinket2"; }
        if (loc.Contains("правая рука") || loc.Contains("mainhand") || loc.Contains("двуруч") || loc.Contains("одноруч") || loc.Contains("2hweapon")) return "MainHand";
        if (loc.Contains("левая рука") || loc.Contains("offhand") || loc.Contains("щит") || loc.Contains("shield") || loc.Contains("holdable")) return "OffHand";
        if (loc.Contains("реликвия") || loc.Contains("тотем") || loc.Contains("дальний") || loc.Contains("relic") || loc.Contains("ranged")) return "Relic";

        return slotNum switch
        {
            1 => "Head", 2 => "Neck", 3 => "Shoulder", 4 => "Shirt", 5 => "Chest",
            6 => "Waist", 7 => "Legs", 8 => "Feet", 9 => "Wrist", 10 => "Hands",
            11 or 12 => (++usedFingers <= 1 ? "Finger1" : "Finger2"),
            13 or 14 => (++usedTrinkets <= 1 ? "Trinket1" : "Trinket2"),
            15 => "Back", 16 => "MainHand", 17 => "OffHand", 18 => "Relic", 19 => "Tabard",
            _ => null
        };
    }

    ToolTip BuildItemTooltip(JsonElement item, string name, int quality, int ilvl, string equipLoc, List<string> lines)
    {
        var panel = new StackPanel { MaxWidth = 420 };
        Brush qBrush = QualityBrush(quality);

        panel.Children.Add(new TextBlock { Text = name, Foreground = qBrush, FontSize = 15, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) });
        if (ilvl > 0) panel.Children.Add(new TextBlock { Text = $"Уровень предмета: {ilvl}", Foreground = Brush("#FFD100"), FontSize = 12 });
        if (!string.IsNullOrWhiteSpace(equipLoc)) panel.Children.Add(new TextBlock { Text = $"Слот: {equipLoc}", Foreground = Brush("#9AA4B2"), FontSize = 11, Margin = new Thickness(0, 0, 0, 4) });

        foreach (var l in lines)
        {
            if (string.IsNullOrWhiteSpace(l) || l == name) continue;
            string low = l.ToLowerInvariant();
            Brush fg = Brush("#FFFFFF");
            if (low.Contains("зачаровано") || low.Contains("чары")) fg = Brush("#FFB000");
            else if (low.Contains("самоцвет") || low.Contains("камень") || low.Contains("гнездо") || low.Contains("бонус") || l.StartsWith("◆") || l.StartsWith("◇")) fg = Brush("#00E5FF");
            else if (l.StartsWith("+") || low.Contains("сила заклинаний") || low.Contains("интеллект") || low.Contains("крит") || low.Contains("меткость") || low.Contains("скорость") || low.Contains("спд") || low.Contains("выносливость") || low.Contains("дух")) fg = Brush("#1EFF00");
            else if (low.Contains("уровень предмета") || low.Contains("уникальный") || low.Contains("требуется")) fg = Brush("#FFD100");

            panel.Children.Add(new TextBlock { Text = l, Foreground = fg, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 1, 0, 1) });
        }

        return new ToolTip
        {
            Content = panel,
            Background = Brush("#0A0A0E"),
            BorderBrush = qBrush,
            BorderThickness = new Thickness(1.5),
            Padding = new Thickness(8),
            HasDropShadow = true,
            Placement = PlacementMode.Mouse
        };
    }

    static bool SameItem(ItemOption a, ItemOption b)
    {
        if (a == null && b == null) return true;
        if (a == null || b == null) return false;
        return a.Name == b.Name && a.Ilvl == b.Ilvl;
    }

    static bool SamePair(ItemOption a1, ItemOption a2, ItemOption b1, ItemOption b2)
    {
        return (SameItem(a1, b1) && SameItem(a2, b2)) || (SameItem(a1, b2) && SameItem(a2, b1));
    }

    static string ItemLabel(ItemOption x) => x == null ? "пусто" : $"{x.Name} [{x.Ilvl}]";

    static string DescribeWeaponPair(ItemOption mh, ItemOption oh)
    {
        if (mh == null && oh == null) return "пусто";
        if (mh != null && mh.IsTwoHanded) return $"{mh.Name} [{mh.Ilvl}] (двуручное)";
        string s = mh != null ? $"{mh.Name} [{mh.Ilvl}]" : "пусто";
        if (oh != null) s += $" + {oh.Name} [{oh.Ilvl}]";
        return s;
    }

    async Task Calculate()
    {
        calc.IsEnabled = false;
        result.Text = "Считаю...";
        resultsList.Items.Clear();

        try
        {
            var baseStats = new Dictionary<string, double>();
            foreach (var key in new[] { "sp", "hit", "crit", "haste", "int" })
            {
                baseStats[key] = stats.TryGetValue(key, out var v) && double.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : 0;
            }

            var standardGroups = new List<(string slotKey, List<ItemOption> options)>();
            foreach (var slotKey in slotTitles.Keys)
            {
                if (slotKey == "MainHand" || slotKey == "OffHand" || slotKey == "Trinket1" || slotKey == "Trinket2")
                    continue;

                var equippedItem = equippedBySlot.TryGetValue(slotKey, out var eq) ? eq : null;
                var checkedBag = bagItems.Where(b => b.IsChecked && b.PossibleSlotKeys.Contains(slotKey)).ToList();
                if (checkedBag.Count == 0) continue;

                var opts = new List<ItemOption>();
                if (equippedItem != null) opts.Add(equippedItem);
                opts.AddRange(checkedBag);
                opts = opts.GroupBy(x => x.Name + "|" + x.Ilvl).Select(g => g.First()).ToList();
                standardGroups.Add((slotKey, opts));
            }

            var equippedMH = equippedBySlot.TryGetValue("MainHand", out var emh) ? emh : null;
            var equippedOH = equippedBySlot.TryGetValue("OffHand", out var eoh) ? eoh : null;
            if (equippedMH != null && equippedMH.IsTwoHanded) equippedOH = null;

            var mhPool = new List<ItemOption>();
            if (equippedMH != null) mhPool.Add(equippedMH);
            mhPool.AddRange(bagItems.Where(b => b.IsChecked && b.PossibleSlotKeys.Contains("MainHand")));
            mhPool = mhPool.GroupBy(x => x.Name + "|" + x.Ilvl).Select(g => g.First()).ToList();

            var ohPool = new List<ItemOption>();
            if (equippedOH != null) ohPool.Add(equippedOH);
            ohPool.AddRange(bagItems.Where(b => b.IsChecked && b.PossibleSlotKeys.Contains("OffHand")));
            ohPool = ohPool.GroupBy(x => x.Name + "|" + x.Ilvl).Select(g => g.First()).ToList();

            var weaponStates = new List<Dictionary<string, ItemOption>>();
            weaponStates.Add(new Dictionary<string, ItemOption>
            {
                ["MainHand"] = equippedMH,
                ["OffHand"] = equippedMH?.IsTwoHanded == true ? null : equippedOH
            });

            foreach (var mh in mhPool)
            {
                if (mh == null) continue;
                if (mh.IsTwoHanded)
                {
                    weaponStates.Add(new Dictionary<string, ItemOption> { ["MainHand"] = mh, ["OffHand"] = null });
                }
                else
                {
                    if (ohPool.Count == 0)
                        weaponStates.Add(new Dictionary<string, ItemOption> { ["MainHand"] = mh, ["OffHand"] = null });
                    else
                        foreach (var oh in ohPool)
                            weaponStates.Add(new Dictionary<string, ItemOption> { ["MainHand"] = mh, ["OffHand"] = oh });
                }
            }

            weaponStates = weaponStates
                .GroupBy(st => (st["MainHand"]?.Name + "|" + st["MainHand"]?.Ilvl + "|" + (st["OffHand"] == null ? "null" : st["OffHand"].Name + "|" + st["OffHand"].Ilvl)))
                .Select(g => g.First())
                .ToList();

            var trinketPool = new List<ItemOption>();
            equippedBySlot.TryGetValue("Trinket1", out var baseT1);
            equippedBySlot.TryGetValue("Trinket2", out var baseT2);
            if (baseT1 != null) trinketPool.Add(baseT1);
            if (baseT2 != null) trinketPool.Add(baseT2);
            trinketPool.AddRange(bagItems.Where(b => b.IsChecked && b.PossibleSlotKeys.Contains("Trinket1")));
            trinketPool = trinketPool.GroupBy(x => x.Name + "|" + x.Ilvl).Select(g => g.First()).ToList();

            var trinketPairs = new List<Dictionary<string, ItemOption>>();
            if (trinketPool.Count >= 2)
            {
                for (int i = 0; i < trinketPool.Count; i++)
                    for (int j = i + 1; j < trinketPool.Count; j++)
                        trinketPairs.Add(new Dictionary<string, ItemOption>
                        {
                            ["Trinket1"] = trinketPool[i],
                            ["Trinket2"] = trinketPool[j]
                        });
            }
            else if (trinketPool.Count == 1)
            {
                trinketPairs.Add(new Dictionary<string, ItemOption> { ["Trinket1"] = trinketPool[0], ["Trinket2"] = null });
            }
            else
            {
                trinketPairs.Add(new Dictionary<string, ItemOption> { ["Trinket1"] = null, ["Trinket2"] = null });
            }

            var combos = new List<Dictionary<string, ItemOption>> { new Dictionary<string, ItemOption>() };
            const int maxCombos = 300;
            bool truncated = false;

            void Expand(List<Dictionary<string, ItemOption>> states)
            {
                var next = new List<Dictionary<string, ItemOption>>();
                foreach (var c in combos)
                {
                    foreach (var st in states)
                    {
                        var nc = new Dictionary<string, ItemOption>(c);
                        foreach (var kv in st) nc[kv.Key] = kv.Value;
                        next.Add(nc);
                        if (next.Count >= maxCombos) { truncated = true; break; }
                    }
                    if (truncated) break;
                }
                combos = next;
            }

            foreach (var (slotKey, options) in standardGroups)
            {
                var states = options.Select(o => new Dictionary<string, ItemOption> { [slotKey] = o }).ToList();
                Expand(states);
            }
            Expand(weaponStates);
            Expand(trinketPairs);

            if (truncated)
                resultsList.Items.Add($"Слишком много комбинаций, показаны первые {maxCombos}.");

            var results = new List<(string desc, double dps)>();
            var baseOHNorm = equippedMH?.IsTwoHanded == true ? null : equippedOH;

            await Task.Run(() =>
            {
                foreach (var combo in combos)
                {
                    var newStats = new Dictionary<string, double>(baseStats);
                    var changes = new List<string>();

                    void ApplyDiff(ItemOption eq, ItemOption ch)
                    {
                        if (SameItem(eq, ch)) return;
                        if (eq != null)
                            foreach (var s in eq.Stats)
                                newStats[s.Key] = (newStats.TryGetValue(s.Key, out var cur) ? cur : 0) - s.Value;
                        if (ch != null)
                            foreach (var s in ch.Stats)
                                newStats[s.Key] = (newStats.TryGetValue(s.Key, out var cur) ? cur : 0) + s.Value;
                    }

                    foreach (var kv in combo)
                    {
                        string slotKey = kv.Key;
                        if (slotKey == "MainHand" || slotKey == "OffHand" || slotKey == "Trinket1" || slotKey == "Trinket2")
                            continue;

                        ItemOption ch = kv.Value;
                        ItemOption eq = equippedBySlot.TryGetValue(slotKey, out var e) ? e : null;
                        if (SameItem(eq, ch)) continue;

                        ApplyDiff(eq, ch);
                        changes.Add($"{slotTitles[slotKey]}: {ItemLabel(ch)}");
                    }

                    ItemOption finalMH = combo.ContainsKey("MainHand") ? combo["MainHand"] : equippedMH;
                    ItemOption finalOH = combo.ContainsKey("OffHand") ? combo["OffHand"] : baseOHNorm;
                    if (finalMH != null && finalMH.IsTwoHanded) finalOH = null;

                    if (!SameItem(finalMH, equippedMH) || !SameItem(finalOH, baseOHNorm))
                    {
                        ApplyDiff(equippedMH, finalMH);
                        ApplyDiff(baseOHNorm, finalOH);
                        changes.Add($"Оружие: {DescribeWeaponPair(finalMH, finalOH)} (вместо {DescribeWeaponPair(equippedMH, baseOHNorm)})");
                    }

                    ItemOption finalT1 = combo.ContainsKey("Trinket1") ? combo["Trinket1"] : baseT1;
                    ItemOption finalT2 = combo.ContainsKey("Trinket2") ? combo["Trinket2"] : baseT2;

                    if (!SamePair(finalT1, finalT2, baseT1, baseT2))
                    {
                        ApplyDiff(baseT1, finalT1);
                        ApplyDiff(baseT2, finalT2);
                        changes.Add($"Аксессуары: {ItemLabel(finalT1)} + {ItemLabel(finalT2)} (вместо {ItemLabel(baseT1)} + {ItemLabel(baseT2)})");
                    }

                    foreach (var k in new[] { "sp", "hit", "crit", "haste", "int" })
                        newStats[k] = Math.Max(0, newStats.TryGetValue(k, out var val) ? val : 0);

                    string line = $"ES1;sp={newStats["sp"].ToString("0.##", CultureInfo.InvariantCulture)};hit={newStats["hit"].ToString("0.##", CultureInfo.InvariantCulture)};crit={newStats["crit"].ToString("0.##", CultureInfo.InvariantCulture)};haste={newStats["haste"].ToString("0.##", CultureInfo.InvariantCulture)};int={newStats["int"].ToString("0.##", CultureInfo.InvariantCulture)}";

                    double dps = 0;
                    try { dps = Sim.Dps(line); } catch { dps = -1; }
                    string desc = changes.Count == 0 ? "Базовый (текущая экипировка)" : string.Join("; ", changes);
                    results.Add((desc, dps));
                }
            });

            results = results.OrderByDescending(r => r.dps).ToList();
            foreach (var r in results)
                resultsList.Items.Add($"{r.dps:F1} DPS — {r.desc}");

            if (results.Count > 0)
            {
                var best = results[0];
                result.Text = $"Лучший DPS: {best.dps:F1} ({best.desc})";
            }
            else
            {
                result.Text = "Нет результатов.";
            }
        }
        catch (Exception e)
        {
            result.Text = e.Message;
        }
        calc.IsEnabled = true;
    }

    [STAThread]
    static void Main() => new Application().Run(new MainWindow());
}

class ItemOption : INotifyPropertyChanged
{
    public string Name { get; set; }
    public int Ilvl { get; set; }
    public int Quality { get; set; }
    public string SlotKey { get; set; }
    public List<string> PossibleSlotKeys { get; set; } = new();
    public Dictionary<string, double> Stats { get; set; } = new();
    public bool IsSelectable { get; set; }
    public bool IsTwoHanded { get; set; }
    public bool IsOneHanded { get; set; }
    public bool IsOffHand { get; set; }
    private bool _isChecked;
    public bool IsChecked
    {
        get => _isChecked;
        set { _isChecked = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsChecked))); }
    }
    public string DisplayName => $"[{Ilvl}] {Name}";
    public Brush QualityBrush => MainWindow.QualityBrush(Quality);
    public event PropertyChangedEventHandler PropertyChanged;
}