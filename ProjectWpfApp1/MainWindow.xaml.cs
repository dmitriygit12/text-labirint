using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace ProjectWpfApp1
{
    public partial class MainWindow : Window
    {
        public class Item
        {
            public string Title { get; set; }
            public string Type { get; set; }
            public string Stats { get; set; }
            public int Price { get; set; }
            public int Value { get; set; }
        }

        public class Enemy
        {
            public string Name { get; set; }
            public int Hp { get; set; }
            public int Damage { get; set; }
            public int GoldReward { get; set; }
            public Item Loot { get; set; }
        }

        public ObservableCollection<Item> Tasks { get; set; }
        public List<Item> ShopItems { get; set; }
        public int MaxInventory = 5;

        public int playerHp = 100;
        public int maxPlayerHp = 100;
        public int baseFistDamage = 5;
        public int playerGold = 1000;
        public int manna = 100;

        string[,] map = new string[5, 5]
        {
            { "", "/images/finish_room_1.jpg", "", "/images/finish_room_2.jpg", "" },
            { "/images/room_1.jpg", "/images/crossroad_1.jpg", "/images/crossroad_2.jpg", "/images/room_3.jpg", "" },
            { "", "/images/crossroad_3.jpg", "/images/room_4.jpg", "/images/crossroad_4.jpg", "" },
            { "/images/finish_room_3.jpg", "/images/crossroad_5.jpg", "/images/finish_room_4.jpg", "/images/room_1.jpg", "" },
            { "", "", "", "", "" }
        };

        Dictionary<string, Enemy> enemies = new Dictionary<string, Enemy>();
        Dictionary<string, List<Item>> chests = new Dictionary<string, List<Item>>();
        Enemy currentEnemy = null;

        int playerRow = 2;
        int playerCol = 2;

        bool isInventoryOpen = false;
        bool isShopOpen = false;
        bool isBattleActive = false;
        bool isBattleItemMenuOpen = false;
        bool isGameOver = false;
        int finishRow = 0;
        int finishCol = 1;
        Dictionary<string, List<Item>> customShops = new Dictionary<string, List<Item>>();


        public MainWindow(string[,] customMap, int startR, int startC, int finR, int finC,
                  Dictionary<string, Enemy> customEnemies, Dictionary<string, List<Item>> shops, Dictionary<string, List<Item>> customChests)
        {
            InitializeComponent();
            Tasks = new ObservableCollection<Item>();

            AddItem(new Item { Title = "Зелье здоровья", Type = "Расходник", Stats = "+50 HP", Price = 25, Value = 50 });
            AddItem(new Item { Title = "Меч", Type = "Оружие", Stats = "Урон: 15", Price = 50, Value = 15 });

            map = customMap;
            playerRow = startR;
            playerCol = startC;
            finishRow = finR;
            finishCol = finC;
            enemies = customEnemies;
            customShops = shops;

            chests = customChests;

            DataContext = this;
            ShowRoom();
            ShowActions();
        }

        public bool AddItem(Item item)
        {
            if (Tasks.Count < MaxInventory)
            {
                Tasks.Add(item);
                return true;
            }
            return false;
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            if (isGameOver) return;

            if (sender is Button button)
            {
                string action = button.Content.ToString();

                if (isInventoryOpen)
                {
                    if (action == "Закрыть") ToggleInventory();
                }

                else if (isShopOpen)
                {
                    if (action == "Отмена")
                    {
                        isShopOpen = false;
                        Print($"Магазин. HP: {playerHp}/{maxPlayerHp} | Золото: {playerGold}");
                        ShowActions();
                    }
                    else if (button.Tag is Item selectedItem)
                    {
                        BuyItem(selectedItem);
                    }
                }

                else if (isBattleActive && isBattleItemMenuOpen)
                {
                    if (action == "Отмена")
                    {
                        isBattleItemMenuOpen = false;
                        Print($"Бой с {currentEnemy.Name} (HP: {currentEnemy.Hp}) | Ваше HP: {playerHp}");
                        ShowActions();
                    }
                    else if (button.Tag is Item battleItem)
                    {
                        UseBattleItem(battleItem);
                    }
                }

                else if (isBattleActive)
                {
                    HandleBattleAction(action);
                }

                else
                {
                    if (action == "Просмотр инвентаря")
                    {
                        ToggleInventory();
                    }
                    else if (action == "Перейти к покупке")
                    {
                        string key = $"{playerRow},{playerCol}";
                        if (customShops.ContainsKey(key))
                            ShopItems = customShops[key];

                        isShopOpen = true;
                        Print($"Выберите товар. Золото: {playerGold} | Мест: {Tasks.Count}/{MaxInventory}");
                        ShowActions();
                    }
                    else if (action == "Получить предметы из сундука")
                    {
                        OpenChest();
                    }
                    else
                    {
                        PathCheck(action);
                    }
                }
            }
        }

        private void OpenChest()
        {
            string key = $"{playerRow},{playerCol}";
            if (!chests.ContainsKey(key) || chests[key].Count == 0)
            {
                Print("Сундук пуст.");
                ShowActions();
                return;
            }

            List<Item> chestItems = chests[key];
            int freeSlots = MaxInventory - Tasks.Count;

            if (freeSlots < chestItems.Count)
            {
                Print($"Недостаточно места в инвентаре! В сундуке предметов: {chestItems.Count}, свободных слотов: {freeSlots}.");
                return;
            }

            List<string> receivedNames = new List<string>();
            foreach (Item item in chestItems)
            {
                AddItem(item);
                receivedNames.Add(item.Title);
            }

            chestItems.Clear();
            Print($"Вы открыли сундук и получили: {string.Join(", ", receivedNames)}! Мест: {Tasks.Count}/{MaxInventory}");
            ShowActions();
        }

        private bool HasNonEmptyChest()
        {
            string key = $"{playerRow},{playerCol}";
            return chests.ContainsKey(key) && chests[key].Count > 0;
        }

        private void HandleBattleAction(string action)
        {
            if (action == "Использовать предмет")
            {
                var usableItems = Tasks.Where(i => i.Type == "Оружие" || i.Type == "Расходник").ToList();
                if (usableItems.Count == 0)
                {
                    Print("Нет подходящих предметов");
                    return;
                }

                isBattleItemMenuOpen = true;
                Print("Выберите предмет для использования:");
                ShowActions();
            }
            else if (action == "Бить кулаками")
            {
                currentEnemy.Hp -= baseFistDamage;
                string log = $"Вы ударили кулаками и нанесли {baseFistDamage} урона! ";
                if (CheckEnemyDeath(log)) return;
                EnemyTurn(log);
            }
            else if (action == "Ничего не делать")
            {
                string log = "Вы пропустили ход. ";
                EnemyTurn(log);
            }
        }
        private void UseBattleItem(Item item)
        {
            isBattleItemMenuOpen = false;
            string log = "";
            if (item.Type == "Оружие")
            {
                currentEnemy.Hp -= item.Value;
                log = $"Вы атаковали ({item.Title}) и нанесли {item.Value} урона! ";
                if (CheckEnemyDeath(log)) return;
            }
            else if (item.Type == "Расходник")
            {
                playerHp = Math.Min(maxPlayerHp, playerHp + item.Value);
                Tasks.Remove(item);
                log = $"Вы использовали {item.Title} (+{item.Value} HP). ";
            }
            EnemyTurn(log);
        }
        private bool CheckEnemyDeath(string log)
        {
            if (currentEnemy.Hp <= 0)
            {
                string key = $"{playerRow},{playerCol}";
                enemies.Remove(key);
                playerGold += currentEnemy.GoldReward;
                log += $"\n{currentEnemy.Name} повержен! Получено {currentEnemy.GoldReward} золота.";
                if (currentEnemy.Loot != null)
                {
                    if (AddItem(currentEnemy.Loot))
                        log += $" Лут: {currentEnemy.Loot.Title} добавлен в инвентарь.";
                    else
                        log += $" Лут: {currentEnemy.Loot.Title} (нет места в инвентаре!).";
                }
                isBattleActive = false;
                currentEnemy = null;
                Print(log);
                ShowActions();
                return true;
            }
            return false;
        }
        private void EnemyTurn(string log)
        {
            playerHp -= currentEnemy.Damage;
            log += $"\n{currentEnemy.Name} атакует и наносит {currentEnemy.Damage} урона!";
            if (playerHp <= 0)
            {
                playerHp = 0;
                isGameOver = true;
                isBattleActive = false;
                Print("У вас закончилось здоровье");
                ShowActions();
                return;
            }
            log += $"\n[Ваше HP: {playerHp}/{maxPlayerHp} | {currentEnemy.Name} HP: {currentEnemy.Hp}]";
            Print(log);
            ShowActions();
        }
        private void BuyItem(Item item)
        {
            if (Tasks.Count >= MaxInventory)
            {
                Print("Инвентарь заполнен! Освободите место перед покупкой.");
                return;
            }
            if (playerGold < item.Price)
            {
                Print($"Недостаточно золота! Нужно: {item.Price}, у вас: {playerGold}.");
                return;
            }
            playerGold -= item.Price;
            AddItem(new Item
            {
                Title = item.Title,
                Type = item.Type,
                Stats = item.Stats,
                Price = item.Price,
                Value = item.Value
            });
            Print($"Куплено: {item.Title}! Золото: {playerGold} | Мест: {Tasks.Count}/{MaxInventory}");
        }
        public void PathCheck(string path)
        {
            int nextRow = playerRow;
            int nextCol = playerCol;
            switch (path)
            {
                case "Пойти вверх": nextRow--; break;
                case "Пойти вниз": nextRow++; break;
                case "Пойти влево": nextCol--; break;
                case "Пойти вправо": nextCol++; break;
            }
            if (nextRow < 0 || nextRow >= 5 || nextCol < 0 || nextCol >= 5 || string.IsNullOrEmpty(map[nextRow, nextCol]))
            {
                Print("Туда пройти нельзя");
                return;
            }
            else if ((playerRow == finishRow && playerCol == finishCol) || map[playerRow, playerCol].Contains("finish_room"))
            {
                isGameOver = true;
                Print("Конец! Вы дошли до финиша.");
            }
            playerRow = nextRow;
            playerCol = nextCol;
            ShowRoom();
            string key = $"{playerRow},{playerCol}";
            if (enemies.ContainsKey(key))
            {
                currentEnemy = enemies[key];
                isBattleActive = true;
                isBattleItemMenuOpen = false;
                Print($"На вас напал {currentEnemy.Name}! (HP: {currentEnemy.Hp}, Урон: {currentEnemy.Damage})\nВаш ход! Ваше HP: {playerHp}/{maxPlayerHp}");
            }
            else if (map[playerRow, playerCol].Contains("finish_room"))
            {
                isGameOver = true;
                Print("Конец! Вы дошли до финиша.");
            }
            ShowActions();
        }
        public void ShowRoom()
        {
            try
            {
                string imagePath = map[playerRow, playerCol];
                if (string.IsNullOrEmpty(imagePath))
                {
                    MyImage.Source = null;
                    return;
                }
                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri($"pack://application:,,,{imagePath}", UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();
                MyImage.Source = bitmap;
                if (IsInShop())
                    Print($"Вы в магазине! HP: {playerHp}/{maxPlayerHp} | Золото: {playerGold}");
                else if (HasNonEmptyChest())
                    Print($"Вы нашли сундук! HP: {playerHp}/{maxPlayerHp} | Золото: {playerGold}");
                else
                    Print($"Позиция: ({playerRow}, {playerCol}) | HP: {playerHp}/{maxPlayerHp} | Золото: {playerGold}");
            }
            catch (Exception ex)
            {
                Print($"Ошибка загрузки: {ex.Message}");
            }
        }
        private bool IsInShop() => customShops.ContainsKey($"{playerRow},{playerCol}") || map[playerRow, playerCol].Contains("shop");

        public void Print(string text) => StatusTextBlock.Text = text;
        private void ToggleInventory()
        {
            isInventoryOpen = !isInventoryOpen;
            if (isInventoryOpen)
            {
                MyImage.Visibility = Visibility.Collapsed;
                MyListBox.Visibility = Visibility.Visible;
                MyListBox.Height = 320;
                Print(Tasks.Count == 0
                ? $"- Нет предметов - | HP: {playerHp}/{maxPlayerHp} | Золото: {playerGold}"
                : $"Инвентарь ({Tasks.Count}/{MaxInventory}) | HP: {playerHp}/{maxPlayerHp} | Золото: {playerGold}");
            }
            else
            {
                MyListBox.Visibility = Visibility.Collapsed;
                MyImage.Visibility = Visibility.Visible;
                Print($"Позиция: ({playerRow}, {playerCol}) | HP: {playerHp}/{maxPlayerHp} | Золото: {playerGold}");
            }
            ShowActions();
        }
        private void ShowActions()
        {
            Button[] buttons = { Button1, Button2, Button3, Button4, Button5, Button6 };
            foreach (Button btn in buttons)
            {
                btn.Visibility = Visibility.Collapsed;
                btn.Tag = null;
            }
            if (isGameOver) return;
            if (isInventoryOpen)
            {
                Button1.Content = "Закрыть";
                Button1.Visibility = Visibility.Visible;
            }
            else if (isShopOpen)
            {
                int btnIndex = 0;
                for (int i = 0; i < ShopItems.Count && btnIndex < buttons.Length - 1; i++)
                {
                    Item item = ShopItems[i];
                    buttons[btnIndex].Content = $"Купить: {item.Title} ({item.Price} зол.)";
                    buttons[btnIndex].Tag = item;
                    buttons[btnIndex].Visibility = Visibility.Visible;
                    btnIndex++;
                }
                buttons[btnIndex].Content = "Отмена";
                buttons[btnIndex].Visibility = Visibility.Visible;
            }
            else if (isBattleActive)
            {
                if (isBattleItemMenuOpen)
                {
                    int btnIndex = 0;
                    for (int i = 0; i < Tasks.Count && btnIndex < buttons.Length - 1; i++)
                    {
                        Item item = Tasks[i];
                        if (item.Type == "Оружие" || item.Type == "Расходник")
                        {
                            buttons[btnIndex].Content = $"{btnIndex + 1}. {item.Title} ({item.Stats})";
                            buttons[btnIndex].Tag = item;
                            buttons[btnIndex].Visibility = Visibility.Visible;
                            btnIndex++;
                        }
                    }
                    buttons[btnIndex].Content = "Отмена";
                    buttons[btnIndex].Visibility = Visibility.Visible;
                }
                else
                {
                    Button1.Content = "Использовать предмет";
                    Button1.Visibility = Visibility.Visible;
                    Button2.Content = "Бить кулаками";
                    Button2.Visibility = Visibility.Visible;
                    Button3.Content = "Ничего не делать";
                    Button3.Visibility = Visibility.Visible;
                }
            }
            else
            {
                Button1.Content = "Просмотр инвентаря";
                Button1.Visibility = Visibility.Visible;
                Button2.Content = "Пойти вверх";
                Button2.Visibility = Visibility.Visible;
                Button3.Content = "Пойти вниз";
                Button3.Visibility = Visibility.Visible;
                Button4.Content = "Пойти влево";
                Button4.Visibility = Visibility.Visible;
                Button5.Content = "Пойти вправо";
                Button5.Visibility = Visibility.Visible;
                if (IsInShop())
                {
                    Button6.Content = "Перейти к покупке";
                    Button6.Visibility = Visibility.Visible;
                }
                else if (HasNonEmptyChest())
                {
                    Button6.Content = "Получить предметы из сундука";
                    Button6.Visibility = Visibility.Visible;
                }
            }
        }
    }
}


