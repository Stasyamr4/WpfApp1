using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using SimplexMethodRoseApp.Models;

namespace SimplexMethodRoseApp
{
    public partial class MainWindow : Window
    {
        private SimplexProblem _currentProblem;
        private SimplexResult _lastResult;

        private TextBox[] _objBoxes;
        private TextBox[,] _matrixBoxes;
        private ComboBox[] _signCombos;
        private TextBox[] _rhsBoxes;

        public MainWindow()
        {
            InitializeComponent();
            LoadProblemToUi(SimplexProblem.CreateDefaultVariant());
        }

        private void LoadProblemToUi(SimplexProblem p)
        {
            _currentProblem = p;
            _lastResult = null;
            ResultCard.Visibility = Visibility.Collapsed;
            ResultSummaryCard.Visibility = Visibility.Collapsed;

            VarsCountBox.Text = p.VariablesCount.ToString();
            ConsCountBox.Text = p.ConstraintsCount.ToString();
            GoalCombo.SelectedIndex = p.IsMaximize ? 0 : 1;
            IntegerCheckBox.IsChecked = p.RequireInteger;

            BuildInputUi(p);
        }

        private void BuildInputUi(SimplexProblem p)
        {
            int n = p.VariablesCount;
            int m = p.ConstraintsCount;
            var cellStyle = (Style)FindResource("CellTextBox");

            _objBoxes = new TextBox[n];
            _matrixBoxes = new TextBox[m, n];
            _signCombos = new ComboBox[m];
            _rhsBoxes = new TextBox[m];

            var navGrid = new TextBox[m + 1, n + 1];

            // 1. Целевая функция
            ObjectivePanel.Children.Clear();
            ObjectivePanel.Children.Add(new TextBlock
            {
                Text = "F(x) =",
                FontSize = 14.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#831843")),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            });

            for (int j = 0; j < n; j++)
            {
                if (j > 0)
                {
                    ObjectivePanel.Children.Add(new TextBlock
                    {
                        Text = "+",
                        FontSize = 14,
                        Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#8C6588")),
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(4, 0, 4, 0)
                    });
                }

                var tb = new TextBox
                {
                    Style = cellStyle,
                    Text = p.Objective[j].ToString("0.####", CultureInfo.InvariantCulture)
                };
                AttachNav(tb, navGrid, 0, j);
                _objBoxes[j] = tb;
                navGrid[0, j] = tb;
                ObjectivePanel.Children.Add(tb);

                ObjectivePanel.Children.Add(new TextBlock
                {
                    Text = $"x{j + 1}",
                    FontSize = 13.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#7E22CE")),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(3, 0, 6, 0)
                });
            }

            // 2. Таблица ограничений
            ConstraintsGrid.Children.Clear();
            ConstraintsGrid.RowDefinitions.Clear();
            ConstraintsGrid.ColumnDefinitions.Clear();

            for (int i = 0; i < m + 1; i++)
                ConstraintsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int j = 0; j < n + 3; j++)
                ConstraintsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            AddHeaderCell(ConstraintsGrid, "Ограничение", 0, 0, "#FDF2F8", "#831843");
            for (int j = 0; j < n; j++)
                AddHeaderCell(ConstraintsGrid, $"x{j + 1}", 0, j + 1, "#FDF2F8", "#831843");
            AddHeaderCell(ConstraintsGrid, "Знак", 0, n + 1, "#FDF2F8", "#831843");
            AddHeaderCell(ConstraintsGrid, "Правая часть (b)", 0, n + 2, "#F3E8FF", "#7E22CE");

            for (int i = 0; i < m; i++)
            {
                AddHeaderCell(ConstraintsGrid, $"({i + 1})", i + 1, 0, "#FDF2F8", "#831843");

                for (int j = 0; j < n; j++)
                {
                    var tb = new TextBox
                    {
                        Style = cellStyle,
                        Text = p.Matrix[i, j].ToString("0.####", CultureInfo.InvariantCulture)
                    };
                    AttachNav(tb, navGrid, i + 1, j);
                    Grid.SetRow(tb, i + 1);
                    Grid.SetColumn(tb, j + 1);
                    ConstraintsGrid.Children.Add(tb);
                    _matrixBoxes[i, j] = tb;
                    navGrid[i + 1, j] = tb;
                }

                var cb = new ComboBox
                {
                    Width = 58,
                    Height = 34,
                    Margin = new Thickness(4, 2.5, 4, 2.5),
                    FontSize = 13.5,
                    HorizontalContentAlignment = HorizontalAlignment.Center,
                    VerticalContentAlignment = VerticalAlignment.Center
                };
                cb.Items.Add("≤");
                cb.Items.Add("≥");
                cb.Items.Add("=");
                cb.SelectedIndex = p.Signs[i] == ConstraintSign.GreaterOrEqual ? 1 : (p.Signs[i] == ConstraintSign.Equal ? 2 : 0);
                Grid.SetRow(cb, i + 1);
                Grid.SetColumn(cb, n + 1);
                ConstraintsGrid.Children.Add(cb);
                _signCombos[i] = cb;

                var bTb = new TextBox
                {
                    Style = cellStyle,
                    Width = 76,
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FAF5FF")),
                    BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E9D5FF")),
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#581C87")),
                    FontWeight = FontWeights.SemiBold,
                    Text = p.Rhs[i].ToString("0.####", CultureInfo.InvariantCulture)
                };
                AttachNav(bTb, navGrid, i + 1, n);
                Grid.SetRow(bTb, i + 1);
                Grid.SetColumn(bTb, n + 2);
                ConstraintsGrid.Children.Add(bTb);
                _rhsBoxes[i] = bTb;
                navGrid[i + 1, n] = bTb;
            }

            UpdateNonNegText(n);
        }

        private void UpdateNonNegText(int n)
        {
            string varsList = n <= 4
                ? string.Join(", ", BuildVarNames(n))
                : $"x1, x2, ..., x{n}";
            bool isInt = IntegerCheckBox != null && IntegerCheckBox.IsChecked == true;
            NonNegText.Text = isInt
                ? $"Условия на переменные: {varsList} ≥ 0, целые"
                : $"Условие неотрицательности: {varsList} ≥ 0";
        }

        private void IntegerCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (_objBoxes != null) UpdateNonNegText(_objBoxes.Length);
        }

        private static string[] BuildVarNames(int n)
        {
            var arr = new string[n];
            for (int j = 0; j < n; j++) arr[j] = $"x{j + 1}";
            return arr;
        }

        private static void AttachNav(TextBox tb, TextBox[,] navGrid, int r, int c)
        {
            tb.GotKeyboardFocus += (s, e) => tb.SelectAll();
            tb.PreviewMouseLeftButtonDown += (s, e) =>
            {
                if (!tb.IsKeyboardFocusWithin)
                {
                    e.Handled = true;
                    tb.Focus();
                }
            };
            tb.PreviewKeyDown += (s, e) =>
            {
                int maxR = navGrid.GetLength(0) - 1;
                int maxC = navGrid.GetLength(1) - 1;
                int nr = r, nc = c;

                if (e.Key == Key.Up) nr--;
                else if (e.Key == Key.Down || e.Key == Key.Enter) nr++;
                else if (e.Key == Key.Left) nc--;
                else if (e.Key == Key.Right) nc++;
                else return;

                if (nr >= 0 && nr <= maxR && nc >= 0 && nc <= maxC && navGrid[nr, nc] != null)
                {
                    navGrid[nr, nc].Focus();
                    e.Handled = true;
                }
            };
        }

        private bool TryReadProblemFromUi(out SimplexProblem problem)
        {
            int n = _objBoxes.Length;
            int m = _rhsBoxes.Length;
            var obj = new double[n];
            var matrix = new double[m, n];
            var signs = new ConstraintSign[m];
            var rhs = new double[m];

            for (int j = 0; j < n; j++)
            {
                if (!TryParseSigned(_objBoxes[j].Text, out obj[j]))
                {
                    problem = null;
                    return false;
                }
            }

            for (int i = 0; i < m; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    if (!TryParseSigned(_matrixBoxes[i, j].Text, out matrix[i, j]))
                    {
                        problem = null;
                        return false;
                    }
                }
                if (!TryParseSigned(_rhsBoxes[i].Text, out rhs[i]))
                {
                    problem = null;
                    return false;
                }
                int idx = _signCombos[i].SelectedIndex;
                signs[i] = idx == 1 ? ConstraintSign.GreaterOrEqual : (idx == 2 ? ConstraintSign.Equal : ConstraintSign.LessOrEqual);
            }

            problem = new SimplexProblem
            {
                VariablesCount = n,
                ConstraintsCount = m,
                IsMaximize = GoalCombo.SelectedIndex == 0,
                RequireInteger = IntegerCheckBox.IsChecked == true,
                Objective = obj,
                Matrix = matrix,
                Signs = signs,
                Rhs = rhs
            };
            _currentProblem = problem;
            return true;
        }

        private static bool TryParseSigned(string text, out double val)
        {
            text = (text ?? string.Empty).Trim().Replace(',', '.');
            return double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out val)
                && !double.IsNaN(val) && !double.IsInfinity(val);
        }

        private void Resize_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(VarsCountBox.Text, out int newN) || !int.TryParse(ConsCountBox.Text, out int newM)
                || newN < 1 || newN > 15 || newM < 1 || newM > 15)
            {
                MessageBox.Show("Введите количество переменных и ограничений от 1 до 15.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SimplexProblem oldP;
            TryReadProblemFromUi(out oldP);
            if (oldP == null) oldP = _currentProblem;

            var next = SimplexProblem.CreateEmpty(newN, newM, GoalCombo.SelectedIndex == 0, IntegerCheckBox.IsChecked == true);
            if (oldP != null)
            {
                for (int j = 0; j < Math.Min(newN, oldP.VariablesCount); j++)
                    next.Objective[j] = oldP.Objective[j];

                for (int i = 0; i < Math.Min(newM, oldP.ConstraintsCount); i++)
                {
                    next.Signs[i] = oldP.Signs[i];
                    next.Rhs[i] = oldP.Rhs[i];
                    for (int j = 0; j < Math.Min(newN, oldP.VariablesCount); j++)
                        next.Matrix[i, j] = oldP.Matrix[i, j];
                }
            }

            LoadProblemToUi(next);
        }

        private void LoadDefaultVariant_Click(object sender, RoutedEventArgs e)
        {
            var v = SimplexProblem.CreateDefaultVariant();
            v.RequireInteger = IntegerCheckBox != null && IntegerCheckBox.IsChecked == true;
            LoadProblemToUi(v);
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            int n = _objBoxes != null ? _objBoxes.Length : 3;
            int m = _rhsBoxes != null ? _rhsBoxes.Length : 4;
            LoadProblemToUi(SimplexProblem.CreateEmpty(n, m, GoalCombo.SelectedIndex == 0, IntegerCheckBox.IsChecked == true));
        }

        private void Solve_Click(object sender, RoutedEventArgs e)
        {
            if (!TryReadProblemFromUi(out var problem))
            {
                MessageBox.Show("Проверьте корректность введённых чисел.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _lastResult = SimplexSolver.Solve(problem);
            RenderResult(problem, _lastResult);
        }

        private void RenderResult(SimplexProblem p, SimplexResult r)
        {
            ResultCard.Visibility = Visibility.Visible;
            ResultSummaryCard.Visibility = Visibility.Visible;
            StatusText.Text = r.Message;
            SolutionCardsPanel.Children.Clear();
            CheckGrid.Children.Clear();
            CheckGrid.RowDefinitions.Clear();
            CheckGrid.ColumnDefinitions.Clear();
            StepsPanel.Children.Clear();

            if (r.Status == SimplexStatus.Optimal && r.Solution != null)
            {
                ObjectiveValueText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#9D174D"));
                ObjectiveValueText.Text = $"F* = {r.ObjectiveValue:0.####}";

                for (int j = 0; j < r.Solution.Length; j++)
                {
                    var card = new Border
                    {
                        Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FDF2F8")),
                        BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F472B6")),
                        BorderThickness = new Thickness(1.2),
                        CornerRadius = new CornerRadius(12),
                        Padding = new Thickness(16, 9, 16, 9),
                        Margin = new Thickness(0, 0, 10, 10)
                    };
                    var sp = new StackPanel();
                    sp.Children.Add(new TextBlock
                    {
                        Text = $"x{j + 1}",
                        FontSize = 11.5,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#8C6588")),
                        HorizontalAlignment = HorizontalAlignment.Center
                    });
                    sp.Children.Add(new TextBlock
                    {
                        Text = r.Solution[j].ToString("0.####", CultureInfo.InvariantCulture),
                        FontSize = 16,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#9D174D")),
                        HorizontalAlignment = HorizontalAlignment.Center
                    });
                    card.Child = sp;
                    SolutionCardsPanel.Children.Add(card);
                }

                CheckSection.Visibility = Visibility.Visible;
                for (int i = 0; i < p.ConstraintsCount + 1; i++)
                    CheckGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                for (int c = 0; c < 5; c++)
                    CheckGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                AddHeaderCell(CheckGrid, "Ограничение", 0, 0, "#FDF2F8", "#831843");
                AddHeaderCell(CheckGrid, "Левая часть", 0, 1, "#FDF2F8", "#831843");
                AddHeaderCell(CheckGrid, "Знак", 0, 2, "#FDF2F8", "#831843");
                AddHeaderCell(CheckGrid, "Правая часть", 0, 3, "#F3E8FF", "#7E22CE");
                AddHeaderCell(CheckGrid, "Остаток / Запас", 0, 4, "#F3E8FF", "#7E22CE");

                for (int i = 0; i < p.ConstraintsCount; i++)
                {
                    double lhs = 0;
                    for (int j = 0; j < p.VariablesCount; j++) lhs += p.Matrix[i, j] * r.Solution[j];
                    double diff = Math.Abs(p.Rhs[i] - lhs);

                    AddDataCell(CheckGrid, $"({i + 1})", i + 1, 0, false);
                    AddDataCell(CheckGrid, lhs.ToString("0.####", CultureInfo.InvariantCulture), i + 1, 1, false);
                    AddDataCell(CheckGrid, SimplexProblem.SignToDisplay(p.Signs[i]), i + 1, 2, false);
                    AddDataCell(CheckGrid, p.Rhs[i].ToString("0.####", CultureInfo.InvariantCulture), i + 1, 3, false);
                    AddDataCell(CheckGrid, diff < 1e-6 ? "0 (активно)" : diff.ToString("0.####", CultureInfo.InvariantCulture), i + 1, 4, diff < 1e-6);
                }
            }
            else
            {
                ObjectiveValueText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#BE123C"));
                ObjectiveValueText.Text = r.Status == SimplexStatus.Infeasible ? "Нет решений" : "Не ограничена";
                CheckSection.Visibility = Visibility.Collapsed;
            }

            if (r.Steps != null)
            {
                foreach (var step in r.Steps)
                {
                    StepsPanel.Children.Add(new TextBlock
                    {
                        Text = step.Title,
                        FontSize = 12.5,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#7E22CE")),
                        Margin = new Thickness(0, 10, 0, 6)
                    });

                    var sv = new ScrollViewer
                    {
                        HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                        VerticalScrollBarVisibility = ScrollBarVisibility.Disabled
                    };
                    var tblGrid = new Grid();
                    int rows = step.Tableau.GetLength(0);
                    int cols = step.Tableau.GetLength(1);

                    for (int i = 0; i <= rows; i++) tblGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                    for (int j = 0; j <= cols; j++) tblGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    AddHeaderCell(tblGrid, "Базис", 0, 0, "#FDF2F8", "#831843");
                    for (int j = 0; j < cols; j++)
                        AddHeaderCell(tblGrid, step.ColumnNames[j], 0, j + 1, "#FDF2F8", "#831843");

                    for (int i = 0; i < rows; i++)
                    {
                        AddHeaderCell(tblGrid, step.RowBasisNames[i], i + 1, 0, i == rows - 1 ? "#F3E8FF" : "#FAF5FF", i == rows - 1 ? "#6B21A8" : "#831843");
                        for (int j = 0; j < cols; j++)
                        {
                            bool isPivot = (i == step.PivotRow && j == step.PivotCol);
                            AddDataCell(tblGrid, step.Tableau[i, j].ToString("0.###", CultureInfo.InvariantCulture), i + 1, j + 1, isPivot);
                        }
                    }

                    sv.Content = tblGrid;
                    StepsPanel.Children.Add(sv);
                }
            }
        }

        private void LoadFile_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Загрузить задачу ЗЛП из файла",
                Filter = "Текстовые файлы (*.txt)|*.txt|Все файлы (*.*)|*.*"
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                var loaded = FileService.LoadProblemFromTxt(dlg.FileName);
                LoadProblemToUi(loaded);
                MessageBox.Show($"Задача успешно загружена ({loaded.VariablesCount} перем., {loaded.ConstraintsCount} огр.).",
                    "Загрузка из файла", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка чтения файла:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveProblem_Click(object sender, RoutedEventArgs e)
        {
            if (!TryReadProblemFromUi(out var problem))
            {
                MessageBox.Show("Проверьте корректность чисел перед сохранением.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dlg = new SaveFileDialog
            {
                Title = "Сохранить исходную задачу в файл",
                Filter = "Текстовые файлы (*.txt)|*.txt",
                DefaultExt = ".txt",
                FileName = $"ЗЛП_{problem.VariablesCount}x{problem.ConstraintsCount}.txt"
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                FileService.SaveProblemToTxt(dlg.FileName, problem);
                MessageBox.Show($"Задача сохранена:\n{dlg.FileName}", "Сохранение", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось сохранить файл:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportSolution_Click(object sender, RoutedEventArgs e)
        {
            if (_lastResult == null || _currentProblem == null)
            {
                MessageBox.Show("Сначала выполните расчёт (кнопка «✦ Найти решение»).", "Экспорт решения", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dlg = new SaveFileDialog
            {
                Title = "Выгрузить решение в файл",
                Filter = "Файлы Excel (*.xlsx)|*.xlsx|Текстовый отчёт (*.txt)|*.txt",
                DefaultExt = ".xlsx",
                FileName = $"Решение_Симплекс_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                string ext = Path.GetExtension(dlg.FileName).ToLowerInvariant();
                if (ext == ".txt")
                    FileService.ExportSolutionToTxt(dlg.FileName, _currentProblem, _lastResult);
                else
                    FileService.ExportSolutionToXlsx(dlg.FileName, _currentProblem, _lastResult);

                MessageBox.Show($"Решение успешно выгружено:\n{dlg.FileName}", "Экспорт решения", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static void AddHeaderCell(Grid grid, string text, int row, int col, string bgHex, string fgHex)
        {
            var border = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(bgHex)),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F5D0E6")),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Margin = new Thickness(2.5),
                Padding = new Thickness(10, 6, 10, 6),
                MinWidth = 62
            };
            border.Child = new TextBlock
            {
                Text = text,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(fgHex)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(border, row);
            Grid.SetColumn(border, col);
            grid.Children.Add(border);
        }

        private static void AddDataCell(Grid grid, string text, int row, int col, bool highlight)
        {
            var border = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(highlight ? "#FCE7F3" : "#FFFDFE")),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(highlight ? "#F472B6" : "#F3E2EC")),
                BorderThickness = new Thickness(highlight ? 1.5 : 1),
                CornerRadius = new CornerRadius(10),
                Margin = new Thickness(2.5),
                Padding = new Thickness(10, 5, 10, 5),
                MinWidth = 62
            };
            border.Child = new TextBlock
            {
                Text = text,
                FontSize = 12.5,
                FontWeight = highlight ? FontWeights.Bold : FontWeights.Normal,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(highlight ? "#9D174D" : "#3D1D3B")),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(border, row);
            Grid.SetColumn(border, col);
            grid.Children.Add(border);
        }
    }
}
