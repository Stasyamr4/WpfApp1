using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace WpfApp1
{
    public partial class MainWindow : Window
    {
        private int _rows = 3;
        private int _cols = 4;
        private readonly List<List<TextBox>> _cells = new List<List<TextBox>>();

        public MainWindow()
        {
            InitializeComponent();
            BuildMatrix();
        }

        private void BuildMatrix()
        {
            MatrixGrid.Children.Clear();
            MatrixGrid.RowDefinitions.Clear();
            MatrixGrid.ColumnDefinitions.Clear();
            _cells.Clear();

            MatrixGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            for (int j = 0; j < _cols; j++)
                MatrixGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
            MatrixGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });

            MatrixGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int i = 0; i < _rows; i++)
                MatrixGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(32) });
            MatrixGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(32) });

            var corner = new TextBlock { Text = "A \\ B", FontWeight = FontWeights.Bold, Margin = new Thickness(6) };
            Grid.SetRow(corner, 0); Grid.SetColumn(corner, 0);
            MatrixGrid.Children.Add(corner);

            for (int j = 0; j < _cols; j++)
            {
                var tb = new TextBlock
                {
                    Text = $"B{j + 1}",
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetRow(tb, 0); Grid.SetColumn(tb, j + 1);
                MatrixGrid.Children.Add(tb);
            }
            var supplyHeader = new TextBlock
            {
                Text = "Запасы",
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(supplyHeader, 0); Grid.SetColumn(supplyHeader, _cols + 1);
            MatrixGrid.Children.Add(supplyHeader);

            for (int i = 0; i < _rows; i++)
            {
                var rowLabel = new TextBlock
                {
                    Text = $"A{i + 1}",
                    FontWeight = FontWeights.Bold,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(6, 0, 6, 0)
                };
                Grid.SetRow(rowLabel, i + 1); Grid.SetColumn(rowLabel, 0);
                MatrixGrid.Children.Add(rowLabel);

                var rowCells = new List<TextBox>();
                for (int j = 0; j < _cols; j++)
                {
                    var tb = new TextBox
                    {
                        Margin = new Thickness(2),
                        VerticalContentAlignment = VerticalAlignment.Center,
                        TextAlignment = TextAlignment.Center
                    };
                    Grid.SetRow(tb, i + 1); Grid.SetColumn(tb, j + 1);
                    MatrixGrid.Children.Add(tb);
                    rowCells.Add(tb);
                }
                var supplyBox = new TextBox
                {
                    Margin = new Thickness(2),
                    VerticalContentAlignment = VerticalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    Background = new SolidColorBrush(Color.FromRgb(0xE3, 0xF2, 0xFD))
                };
                Grid.SetRow(supplyBox, i + 1); Grid.SetColumn(supplyBox, _cols + 1);
                MatrixGrid.Children.Add(supplyBox);
                rowCells.Add(supplyBox);
                _cells.Add(rowCells);
            }

            var demandLabel = new TextBlock
            {
                Text = "Потребности",
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 6, 0)
            };
            Grid.SetRow(demandLabel, _rows + 1); Grid.SetColumn(demandLabel, 0);
            MatrixGrid.Children.Add(demandLabel);

            var demandRow = new List<TextBox>();
            for (int j = 0; j < _cols; j++)
            {
                var tb = new TextBox
                {
                    Margin = new Thickness(2),
                    VerticalContentAlignment = VerticalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    Background = new SolidColorBrush(Color.FromRgb(0xE8, 0xF5, 0xE9))
                };
                Grid.SetRow(tb, _rows + 1); Grid.SetColumn(tb, j + 1);
                MatrixGrid.Children.Add(tb);
                demandRow.Add(tb);
            }
            _cells.Add(demandRow);
        }

        private List<List<string>> Snapshot()
        {
            var snap = new List<List<string>>();
            foreach (var row in _cells)
            {
                var r = new List<string>();
                foreach (var tb in row) r.Add(tb.Text);
                snap.Add(r);
            }
            return snap;
        }

        private void RestoreFromSnapshot(List<List<string>> snap)
        {
            for (int i = 0; i < _cells.Count; i++)
            {
                for (int j = 0; j < _cells[i].Count; j++)
                {
                    if (i < snap.Count && j < snap[i].Count)
                        _cells[i][j].Text = snap[i][j];
                }
            }
        }

        private void BtnAddRow_Click(object sender, RoutedEventArgs e)
        {
            var snap = Snapshot();
            _rows++;
            BuildMatrix();
            RestoreFromSnapshot(snap);
        }

        private void BtnRemoveRow_Click(object sender, RoutedEventArgs e)
        {
            if (_rows <= 1) return;
            var snap = Snapshot();
            _rows--;
            BuildMatrix();
            RestoreFromSnapshot(snap);
        }

        private void BtnAddCol_Click(object sender, RoutedEventArgs e)
        {
            var snap = Snapshot();
            _cols++;
            BuildMatrix();
            RestoreFromSnapshot(snap);
        }

        private void BtnRemoveCol_Click(object sender, RoutedEventArgs e)
        {
            if (_cols <= 1) return;
            var snap = Snapshot();
            _cols--;
            BuildMatrix();
            RestoreFromSnapshot(snap);
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            foreach (var row in _cells)
                foreach (var tb in row)
                    tb.Text = "";
            TxtResult.Text = "Нажмите «Решить» для построения плана...";
        }

        private void BtnSample_Click(object sender, RoutedEventArgs e)
        {
            _rows = 3; _cols = 4;
            BuildMatrix();
            double[,] costs =
            {
                { 4, 3, 5, 6 },
                { 7, 2, 4, 5 },
                { 3, 8, 6, 9 }
            };
            double[] supply = { 80, 60, 100 };
            double[] demand = { 50, 70, 60, 60 };

            for (int i = 0; i < _rows; i++)
            {
                for (int j = 0; j < _cols; j++)
                    _cells[i][j].Text = costs[i, j].ToString();
                _cells[i][_cols].Text = supply[i].ToString();
            }
            for (int j = 0; j < _cols; j++)
                _cells[_rows][j].Text = demand[j].ToString();
        }

        private void BtnSolve_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                double[,] costs = new double[_rows, _cols];
                double[] supply = new double[_rows];
                double[] demand = new double[_cols];

                for (int i = 0; i < _rows; i++)
                {
                    for (int j = 0; j < _cols; j++)
                    {
                        if (!int.TryParse(_cells[i][j].Text.Trim(), out int c) || c < 0)
                            throw new Exception($"Некорректный тариф в клетке A{i + 1},B{j + 1}.");
                        costs[i, j] = c;
                    }
                    if (!int.TryParse(_cells[i][_cols].Text.Trim(), out int s) || s < 0)
                        throw new Exception($"Некорректный запас у поставщика A{i + 1}.");
                    supply[i] = s;
                }
                for (int j = 0; j < _cols; j++)
                {
                    if (!int.TryParse(_cells[_rows][j].Text.Trim(), out int d) || d < 0)
                        throw new Exception($"Некорректная потребность у потребителя B{j + 1}.");
                    demand[j] = d;
                }

                int method = CmbMethod.SelectedIndex;
                var result = TransportSolver.Solve(costs, supply, demand, method);
                TxtResult.Text = FormatResult(result, method);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private string FormatResult(SolutionResult r, int method)
        {
            var sb = new System.Text.StringBuilder();
            string[] names = { "Метод северо-западного угла", "Метод минимальных элементов", "Метод потенциалов" };
            sb.AppendLine($"=== {names[method]} ===");
            sb.AppendLine(r.Log);
            sb.AppendLine();

            int m = r.Supply.Length, n = r.Demand.Length;
            sb.AppendLine("План (x_ij):");
            sb.Append("     ");
            for (int j = 0; j < n; j++) sb.Append($"B{j + 1,8}");
            sb.AppendLine("   Запас");
            for (int i = 0; i < m; i++)
            {
                sb.Append($"A{i + 1,-3} ");
                for (int j = 0; j < n; j++) sb.Append($"{r.Plan[i, j],8:0.##}");
                sb.AppendLine($"{r.Supply[i],8:0.##}");
            }
            sb.Append("Потр.");
            for (int j = 0; j < n; j++) sb.Append($"{r.Demand[j],8:0.##}");
            sb.AppendLine();
            sb.AppendLine();
            sb.AppendLine($"Суммарная стоимость: {r.TotalCost:0.##}");
            return sb.ToString();
        }

        private void BtnExportExcel_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "transport.csv" };
            if (dlg.ShowDialog() != true) return;

            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < _rows; i++)
            {
                var parts = new List<string>();
                for (int j = 0; j < _cols; j++) parts.Add(_cells[i][j].Text);
                parts.Add(_cells[i][_cols].Text);
                sb.AppendLine(string.Join(";", parts));
            }
            var demandParts = new List<string>();
            for (int j = 0; j < _cols; j++) demandParts.Add(_cells[_rows][j].Text);
            sb.AppendLine(string.Join(";", demandParts));

            System.IO.File.WriteAllText(dlg.FileName, sb.ToString(), System.Text.Encoding.UTF8);
            MessageBox.Show("Сохранено.", "Готово");
        }

        private void BtnImportExcel_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "CSV (*.csv)|*.csv" };
            if (dlg.ShowDialog() != true) return;

            try
            {
                var lines = System.IO.File.ReadAllLines(dlg.FileName)
                    .Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
                int newRows = lines.Count - 1;
                int newCols = lines[0].Split(';').Length - 1;
                _rows = newRows; _cols = newCols;
                BuildMatrix();

                for (int i = 0; i < newRows; i++)
                {
                    var p = lines[i].Split(';');
                    for (int j = 0; j < newCols; j++) _cells[i][j].Text = p[j];
                    _cells[i][_cols].Text = p[newCols];
                }
                var dp = lines[newRows].Split(';');
                for (int j = 0; j < newCols; j++) _cells[_rows][j].Text = dp[j];
                MessageBox.Show("Загружено.", "Готово");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки: " + ex.Message);
            }
        }
    }
}