using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ProjectWpfApp1
{
    public partial class MapEditorWindow : Window
    {
        public string[,] CreatedMap = new string[5, 5];
        public Dictionary<string, MainWindow.Enemy> CreatedEnemies = new Dictionary<string, MainWindow.Enemy>();
        public Dictionary<string, List<MainWindow.Item>> CreatedShops = new Dictionary<string, List<MainWindow.Item>>();
        public Dictionary<string, List<MainWindow.Item>> CreatedChests = new Dictionary<string, List<MainWindow.Item>>();

        public int StartRow = -1;
        public int StartCol = -1;
        public int FinishRow = -1;
        public int FinishCol = -1;

        private Button[,] gridButtons = new Button[5, 5];
        private int selRow = -1;
        private int selCol = -1;

        public MapEditorWindow()
        {
            InitializeComponent();
            InitGrid();
            RefreshGridUI();
        }

        private void InitGrid()
        {
            for (int r = 0; r < 5; r++)
            {
                for (int c = 0; c < 5; c++)
                {
                    CreatedMap[r, c] = "";
                    Button btn = new Button
                    {
                        Tag = new Tuple<int, int>(r, c),
                        Margin = new Thickness(2),
                        FontSize = 11,
                        FontWeight = FontWeights.Bold
                    };
                    btn.Click += Cell_Click;
                    gridButtons[r, c] = btn;
                    MapGrid.Children.Add(btn);
                }
            }
        }

        private void Cell_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is Tuple<int, int> coords)
            {
                selRow = coords.Item1;
                selCol = coords.Item2;
                CellSettingsPanel.IsEnabled = true;
                SelectedCellTitle.Text = $"Выбрана клетка: ({selRow}, {selCol})";
                LoadCellDataToPanel();
                RefreshGridUI();
            }
        }

        private void CreateRoom_Click(object sender, RoutedEventArgs e)
        {
            if (selRow == -1) return;
            if (!string.IsNullOrEmpty(CreatedMap[selRow, selCol]))
            {
                EditorStatusText.Text = "В этой клетке уже есть комната.";
                return;
            }
            if (HasAnyRooms() && !HasAdjacentRoom(selRow, selCol))
            {
                EditorStatusText.Text = "Ошибка! Комнату можно создать только рядом с уже существующей комнатой.";
                return;
            }

            string img = (RoomImageComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "/Images/room_1.jpg";
            CreatedMap[selRow, selCol] = img;

            if (StartRow == -1)
            {
                StartRow = selRow;
                StartCol = selCol;
            }

            EditorStatusText.Text = $"Комната ({selRow}, {selCol}) создана.";
            LoadCellDataToPanel();
            RefreshGridUI();
        }

        private void DeleteRoom_Click(object sender, RoutedEventArgs e)
        {
            if (selRow == -1 || string.IsNullOrEmpty(CreatedMap[selRow, selCol])) return;

            string key = $"{selRow},{selCol}";
            CreatedMap[selRow, selCol] = "";
            CreatedEnemies.Remove(key);
            CreatedShops.Remove(key);
            CreatedChests.Remove(key);

            if (StartRow == selRow && StartCol == selCol) { StartRow = -1; StartCol = -1; }
            if (FinishRow == selRow && FinishCol == selCol) { FinishRow = -1; FinishCol = -1; }

            EditorStatusText.Text = $"Комната ({selRow}, {selCol}) удалена.";
            LoadCellDataToPanel();
            RefreshGridUI();
        }

        private bool HasAnyRooms()
        {
            for (int r = 0; r < 5; r++)
                for (int c = 0; c < 5; c++)
                    if (!string.IsNullOrEmpty(CreatedMap[r, c])) return true;
            return false;
        }

        private bool HasAdjacentRoom(int r, int c)
        {
            int[] dr = { -1, 1, 0, 0 };
            int[] dc = { 0, 0, -1, 1 };
            for (int i = 0; i < 4; i++)
            {
                int nr = r + dr[i];
                int nc = c + dc[i];
                if (nr >= 0 && nr < 5 && nc >= 0 && nc < 5 && !string.IsNullOrEmpty(CreatedMap[nr, nc]))
                    return true;
            }
            return false;
        }

        private void RoomImage_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (selRow != -1 && !string.IsNullOrEmpty(CreatedMap[selRow, selCol]) && RoomImageComboBox.SelectedItem is ComboBoxItem item)
            {
                CreatedMap[selRow, selCol] = item.Content.ToString();
            }
        }

        private void SetStart_Click(object sender, RoutedEventArgs e)
        {
            if (!CheckRoomExists()) return;
            StartRow = selRow;
            StartCol = selCol;
            EditorStatusText.Text = $"Старт установлен в ({selRow}, {selCol}).";
            RefreshGridUI();
        }

        private void SetFinish_Click(object sender, RoutedEventArgs e)
        {
            if (!CheckRoomExists()) return;
            FinishRow = selRow;
            FinishCol = selCol;
            EditorStatusText.Text = $"Финиш установлен в ({selRow}, {selCol}).";
            RefreshGridUI();
        }

        private void IsShop_Changed(object sender, RoutedEventArgs e)
        {
            if (selRow == -1 || string.IsNullOrEmpty(CreatedMap[selRow, selCol]))
            {
                IsShopCheckBox.IsChecked = false;
                return;
            }

            string key = $"{selRow},{selCol}";
            bool isChecked = IsShopCheckBox.IsChecked == true;
            ShopEditorPanel.IsEnabled = isChecked;

            if (isChecked)
            {
                if (!CreatedShops.ContainsKey(key))
                    CreatedShops[key] = new List<MainWindow.Item>();
                CreatedMap[selRow, selCol] = "/Images/merchant_room_1.jpg";
            }
            else
            {
                CreatedShops.Remove(key);
            }
            RefreshShopList();
            RefreshGridUI();
        }

        private void AddShopItem_Click(object sender, RoutedEventArgs e)
        {
            string key = $"{selRow},{selCol}";
            if (!CreatedShops.ContainsKey(key)) return;

            if (!int.TryParse(ShopItemValBox.Text, out int val) || !int.TryParse(ShopItemPriceBox.Text, out int price) || price < 0)
            {
                EditorStatusText.Text = "Введите корректные числа для характеристик и цены.";
                return;
            }

            string type = (ShopItemTypeBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Оружие";
            string statPrefix = type == "Оружие" ? "Урон: " : (type == "Расходник" ? "+" : "Защита: ");
            string statSuffix = type == "Расходник" ? " HP" : "";

            CreatedShops[key].Add(new MainWindow.Item
            {
                Title = ShopItemTitleBox.Text,
                Type = type,
                Value = val,
                Price = price,
                Stats = $"{statPrefix}{val}{statSuffix}"
            });

            RefreshShopList();
            EditorStatusText.Text = "Товар добавлен в магазин.";
        }

        private void RemoveShopItem_Click(object sender, RoutedEventArgs e)
        {
            string key = $"{selRow},{selCol}";
            if (CreatedShops.ContainsKey(key) && ShopItemsList.SelectedIndex >= 0)
            {
                CreatedShops[key].RemoveAt(ShopItemsList.SelectedIndex);
                RefreshShopList();
            }
        }

        private void RefreshShopList()
        {
            ShopItemsList.Items.Clear();
            string key = $"{selRow},{selCol}";
            if (CreatedShops.ContainsKey(key))
            {
                foreach (var item in CreatedShops[key])
                    ShopItemsList.Items.Add($"{item.Title} ({item.Stats}) - {item.Price} зол.");
            }
        }

        private void IsChest_Changed(object sender, RoutedEventArgs e)
        {
            if (selRow == -1 || string.IsNullOrEmpty(CreatedMap[selRow, selCol]))
            {
                IsChestCheckBox.IsChecked = false;
                return;
            }

            string key = $"{selRow},{selCol}";
            bool isChecked = IsChestCheckBox.IsChecked == true;
            ChestEditorPanel.IsEnabled = isChecked;

            if (isChecked)
            {
                if (!CreatedChests.ContainsKey(key))
                    CreatedChests[key] = new List<MainWindow.Item>();
                CreatedMap[selRow, selCol] = "/Images/treasure_room_1.jpg";
            }
            else
            {
                CreatedChests.Remove(key);
            }
            RefreshChestList();
            RefreshGridUI();
        }

        private void AddChestItem_Click(object sender, RoutedEventArgs e)
        {
            string key = $"{selRow},{selCol}";
            if (!CreatedChests.ContainsKey(key)) return;

            if (!int.TryParse(ChestItemValBox.Text, out int val))
            {
                EditorStatusText.Text = "Введите корректное число для характеристик предмета.";
                return;
            }

            string type = (ChestItemTypeBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Оружие";
            string statPrefix = type == "Оружие" ? "Урон: " : (type == "Расходник" ? "+" : "Защита: ");
            string statSuffix = type == "Расходник" ? " HP" : "";

            CreatedChests[key].Add(new MainWindow.Item
            {
                Title = ChestItemTitleBox.Text,
                Type = type,
                Value = val,
                Price = 0,
                Stats = $"{statPrefix}{val}{statSuffix}"
            });

            RefreshChestList();
            EditorStatusText.Text = "Предмет добавлен в сундук.";
        }

        private void RemoveChestItem_Click(object sender, RoutedEventArgs e)
        {
            string key = $"{selRow},{selCol}";
            if (CreatedChests.ContainsKey(key) && ChestItemsList.SelectedIndex >= 0)
            {
                CreatedChests[key].RemoveAt(ChestItemsList.SelectedIndex);
                RefreshChestList();
            }
        }

        private void RefreshChestList()
        {
            ChestItemsList.Items.Clear();
            string key = $"{selRow},{selCol}";
            if (CreatedChests.ContainsKey(key))
            {
                foreach (var item in CreatedChests[key])
                    ChestItemsList.Items.Add($"{item.Title} ({item.Stats})");
            }
        }


        private void HasEnemy_Changed(object sender, RoutedEventArgs e)
        {
            if (selRow == -1 || string.IsNullOrEmpty(CreatedMap[selRow, selCol]))
            {
                HasEnemyCheckBox.IsChecked = false;
                return;
            }

            string key = $"{selRow},{selCol}";
            bool isChecked = HasEnemyCheckBox.IsChecked == true;
            EnemyEditorPanel.IsEnabled = isChecked;

            if (!isChecked)
            {
                CreatedEnemies.Remove(key);
                RefreshGridUI();
            }
        }

        private void SaveEnemy_Click(object sender, RoutedEventArgs e)
        {
            if (!CheckRoomExists()) return;

            if (!int.TryParse(EnemyHpBox.Text, out int hp) || hp <= 0 ||
                !int.TryParse(EnemyDmgBox.Text, out int dmg) || dmg < 0 ||
                !int.TryParse(EnemyGoldBox.Text, out int gold) || gold < 0)
            {
                EditorStatusText.Text = "Ошибка в характеристиках врага! Проверьте числа.";
                return;
            }

            MainWindow.Item lootItem = null;
            if (!string.IsNullOrWhiteSpace(LootTitleBox.Text) && int.TryParse(LootValBox.Text, out int lootVal))
            {
                string lType = (LootTypeBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Оружие";
                string prefix = lType == "Оружие" ? "Урон: " : (lType == "Расходник" ? "+" : "Защита: ");
                lootItem = new MainWindow.Item
                {
                    Title = LootTitleBox.Text,
                    Type = lType,
                    Value = lootVal,
                    Price = 20,
                    Stats = $"{prefix}{lootVal}"
                };
            }
            string key = $"{selRow},{selCol}";
            CreatedEnemies[key] = new MainWindow.Enemy
            {
                Name = EnemyNameBox.Text,
                Hp = hp,
                Damage = dmg,
                GoldReward = gold,
                Loot = lootItem
            };
            EditorStatusText.Text = $"Враг «{EnemyNameBox.Text}» сохранён в клетке ({selRow}, {selCol}).";
            RefreshGridUI();
        }

        private bool CheckRoomExists()
        {
            if (selRow == -1 || string.IsNullOrEmpty(CreatedMap[selRow, selCol]))
            {
                EditorStatusText.Text = "Сначала создайте комнату в этой клетке!";
                return false;
            }
            return true;
        }

        private void LoadCellDataToPanel()
        {
            string key = $"{selRow},{selCol}";
            bool hasRoom = !string.IsNullOrEmpty(CreatedMap[selRow, selCol]);

            IsShopCheckBox.IsEnabled = hasRoom;
            HasEnemyCheckBox.IsEnabled = hasRoom;
            IsChestCheckBox.IsEnabled = hasRoom;

            IsShopCheckBox.IsChecked = CreatedShops.ContainsKey(key);
            ShopEditorPanel.IsEnabled = IsShopCheckBox.IsChecked == true;
            RefreshShopList();

            IsChestCheckBox.IsChecked = CreatedChests.ContainsKey(key);
            ChestEditorPanel.IsEnabled = IsChestCheckBox.IsChecked == true;
            RefreshChestList();

            HasEnemyCheckBox.IsChecked = CreatedEnemies.ContainsKey(key);
            EnemyEditorPanel.IsEnabled = HasEnemyCheckBox.IsChecked == true;

            if (CreatedEnemies.TryGetValue(key, out var enemy))
            {
                EnemyNameBox.Text = enemy.Name;
                EnemyHpBox.Text = enemy.Hp.ToString();
                EnemyDmgBox.Text = enemy.Damage.ToString();
                EnemyGoldBox.Text = enemy.GoldReward.ToString();
                if (enemy.Loot != null)
                {
                    LootTitleBox.Text = enemy.Loot.Title;
                    LootValBox.Text = enemy.Loot.Value.ToString();
                }
            }
        }

        private void RefreshGridUI()
        {
            for (int r = 0; r < 5; r++)
            {
                for (int c = 0; c < 5; c++)
                {
                    Button btn = gridButtons[r, c];
                    string key = $"{r},{c}";
                    bool hasRoom = !string.IsNullOrEmpty(CreatedMap[r, c]);

                    btn.BorderThickness = (r == selRow && c == selCol) ? new Thickness(3) : new Thickness(1);
                    btn.BorderBrush = (r == selRow && c == selCol) ? Brushes.Red : Brushes.Gray;

                    if (!hasRoom)
                    {
                        btn.Background = Brushes.LightGray;
                        btn.Content = $"({r},{c})\nПусто";
                        continue;
                    }

                    List<string> labels = new List<string> { $"({r},{c})" };
                    btn.Background = Brushes.White;

                    if (r == StartRow && c == StartCol) { labels.Add("СТАРТ"); btn.Background = Brushes.LightSkyBlue; }
                    if (r == FinishRow && c == FinishCol) { labels.Add("ФИНИШ"); btn.Background = Brushes.Gold; }
                    if (CreatedShops.ContainsKey(key)) { labels.Add("МАГАЗИН"); btn.Background = Brushes.LightGreen; }
                    if (CreatedChests.ContainsKey(key)) { labels.Add("СУНДУК"); btn.Background = Brushes.Khaki; }
                    if (CreatedEnemies.ContainsKey(key)) { labels.Add($"ВРАГ"); btn.Background = Brushes.LightSalmon; }

                    btn.Content = string.Join("\n", labels);
                }
            }
        }

        private void ClearMap_Click(object sender, RoutedEventArgs e)
        {
            for (int r = 0; r < 5; r++)
                for (int c = 0; c < 5; c++)
                    CreatedMap[r, c] = "";
            CreatedEnemies.Clear();
            CreatedShops.Clear();
            CreatedChests.Clear(); 
            StartRow = StartCol = FinishRow = FinishCol = -1;
            EditorStatusText.Text = "Карта полностью очищена.";
            RefreshGridUI();
        }

        private void StartGame_Click(object sender, RoutedEventArgs e)
        {
            if (StartRow == -1 || FinishRow == -1)
            {
                EditorStatusText.Text = "Перед запуском установите и Старт, и Финиш!";
                return;
            }

            MainWindow gameWindow = new MainWindow(CreatedMap, StartRow, StartCol, FinishRow, FinishCol, CreatedEnemies, CreatedShops, CreatedChests);
            gameWindow.Show();
            this.Close();
        }
    }
}