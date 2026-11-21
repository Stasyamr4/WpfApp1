using System;
using System.Collections.Generic;
using System.Linq;

namespace WpfApp1
{
    public class SolutionResult
    {
        public double[,] Plan { get; set; }
        public double[,] Costs { get; set; }
        public double[] Supply { get; set; }
        public double[] Demand { get; set; }
        public double TotalCost { get; set; }
        public string Log { get; set; }
    }

    public static class TransportSolver
    {
        public static SolutionResult Solve(double[,] rawCosts, double[] rawSupply, double[] rawDemand, int methodIndex)
        {
            // 1. Балансировка
            double sumA = rawSupply.Sum();
            double sumB = rawDemand.Sum();
            int m = rawSupply.Length;
            int n = rawDemand.Length;
            string log = "Задача закрытая.";

            double[,] costs = (double[,])rawCosts.Clone();
            double[] supply = (double[])rawSupply.Clone();
            double[] demand = (double[])rawDemand.Clone();

            if (sumA > sumB)
            {
                n++;
                costs = new double[m, n];
                for (int i = 0; i < m; i++)
                    for (int j = 0; j < n - 1; j++)
                        costs[i, j] = rawCosts[i, j];
                demand = new double[n];
                Array.Copy(rawDemand, demand, n - 1);
                demand[n - 1] = sumA - sumB;
                log = $"Добавлен фиктивный потребитель с потребностью {sumA - sumB}.";
            }
            else if (sumB > sumA)
            {
                m++;
                costs = new double[m, n];
                for (int i = 0; i < m - 1; i++)
                    for (int j = 0; j < n; j++)
                        costs[i, j] = rawCosts[i, j];
                supply = new double[m];
                Array.Copy(rawSupply, supply, m - 1);
                supply[m - 1] = sumB - sumA;
                log = $"Добавлен фиктивный поставщик с запасом {sumB - sumA}.";
            }

            double[,] plan = new double[m, n];
            bool[,] basis = new bool[m, n];

            // 2. Построение опорного плана
            if (methodIndex == 0)
                BuildNorthwestCorner(supply, demand, plan, basis);
            else
                BuildMinCost(supply, demand, costs, plan, basis);

            // 3. Оптимизация методом потенциалов
            if (methodIndex == 2)
                OptimizePotentials(costs, plan, basis);

            // 4. Подсчет стоимости
            double totalCost = 0;
            for (int i = 0; i < m; i++)
                for (int j = 0; j < n; j++)
                    totalCost += plan[i, j] * costs[i, j];

            return new SolutionResult
            {
                Plan = plan,
                Costs = costs,
                Supply = supply,
                Demand = demand,
                TotalCost = totalCost,
                Log = log
            };
        }

        private static void BuildNorthwestCorner(double[] supply, double[] demand, double[,] plan, bool[,] basis)
        {
            int m = supply.Length, n = demand.Length;
            double[] a = (double[])supply.Clone();
            double[] b = (double[])demand.Clone();
            int i = 0, j = 0;

            while (i < m && j < n)
            {
                double val = Math.Min(a[i], b[j]);
                plan[i, j] = val;
                basis[i, j] = true;
                a[i] -= val;
                b[j] -= val;

                if (a[i] == 0 && b[j] == 0)
                {
                    if (i < m - 1) i++;
                    else j++;
                }
                else if (a[i] == 0) i++;
                else j++;
            }
            FillBasisToRequiredCount(basis);
        }

        private static void BuildMinCost(double[] supply, double[] demand, double[,] costs, double[,] plan, bool[,] basis)
        {
            int m = supply.Length, n = demand.Length;
            double[] a = (double[])supply.Clone();
            double[] b = (double[])demand.Clone();

            while (a.Sum() > 0)
            {
                double minC = double.MaxValue;
                int bi = -1, bj = -1;

                for (int i = 0; i < m; i++)
                {
                    if (a[i] == 0) continue;
                    for (int j = 0; j < n; j++)
                    {
                        if (b[j] == 0) continue;
                        if (costs[i, j] < minC)
                        {
                            minC = costs[i, j];
                            bi = i; bj = j;
                        }
                    }
                }

                if (bi == -1) break;

                double val = Math.Min(a[bi], b[bj]);
                plan[bi, bj] = val;
                basis[bi, bj] = true;
                a[bi] -= val;
                b[bj] -= val;
            }
            FillBasisToRequiredCount(basis);
        }

        private static void FillBasisToRequiredCount(bool[,] basis)
        {
            int m = basis.GetLength(0), n = basis.GetLength(1);
            int count = 0;
            for (int i = 0; i < m; i++)
                for (int j = 0; j < n; j++)
                    if (basis[i, j]) count++;

            for (int i = 0; i < m && count < m + n - 1; i++)
            {
                for (int j = 0; j < n && count < m + n - 1; j++)
                {
                    if (!basis[i, j])
                    {
                        basis[i, j] = true;
                        count++;
                    }
                }
            }
        }

        private static void OptimizePotentials(double[,] costs, double[,] plan, bool[,] basis)
        {
            int m = costs.GetLength(0), n = costs.GetLength(1);

            while (true)
            {
                double[] u = new double[m];
                double[] v = new double[n];
                bool[] uFound = new bool[m];
                bool[] vFound = new bool[n];

                uFound[0] = true;

                // Считаем потенциалы
                for (int k = 0; k < m + n; k++)
                {
                    for (int i = 0; i < m; i++)
                    {
                        for (int j = 0; j < n; j++)
                        {
                            if (!basis[i, j]) continue;
                            if (uFound[i] && !vFound[j]) { v[j] = costs[i, j] - u[i]; vFound[j] = true; }
                            if (!uFound[i] && vFound[j]) { u[i] = costs[i, j] - v[j]; uFound[i] = true; }
                        }
                    }
                }

                // Ищем клетку с отрицательной оценкой
                double minD = 0;
                int ri = -1, rj = -1;
                for (int i = 0; i < m; i++)
                {
                    for (int j = 0; j < n; j++)
                    {
                        if (basis[i, j]) continue;
                        double d = costs[i, j] - (u[i] + v[j]);
                        if (d < minD)
                        {
                            minD = d;
                            ri = i; rj = j;
                        }
                    }
                }

                if (ri == -1) break; // Оптимально!

                // Ищем цикл и пересчитываем
                var cycle = FindCycle(basis, ri, rj);
                if (cycle == null) break; // Защита

                double minVal = double.MaxValue;
                for (int k = 1; k < cycle.Count; k += 2)
                {
                    if (plan[cycle[k].Item1, cycle[k].Item2] < minVal)
                        minVal = plan[cycle[k].Item1, cycle[k].Item2];
                }

                for (int k = 0; k < cycle.Count; k++)
                {
                    if (k % 2 == 0) plan[cycle[k].Item1, cycle[k].Item2] += minVal;
                    else plan[cycle[k].Item1, cycle[k].Item2] -= minVal;
                }

                // Меняем базис
                basis[ri, rj] = true;
                for (int k = 1; k < cycle.Count; k += 2)
                {
                    if (plan[cycle[k].Item1, cycle[k].Item2] == 0)
                    {
                        basis[cycle[k].Item1, cycle[k].Item2] = false;
                        break;
                    }
                }
            }
        }

        private static List<Tuple<int, int>> FindCycle(bool[,] basis, int startR, int startC)
        {
            int m = basis.GetLength(0), n = basis.GetLength(1);
            var path = new List<Tuple<int, int>> { Tuple.Create(startR, startC) };
            bool found = false;

            void Dfs(int r, int c, bool isRow)
            {
                if (found) return;
                if (path.Count >= 4 && r == startR && c == startC) { found = true; return; }

                if (isRow)
                {
                    for (int j = 0; j < n; j++)
                    {
                        if (j == c) continue;
                        if (basis[r, j] || (r == startR && j == startC))
                        {
                            if (!path.Any(p => p.Item1 == r && p.Item2 == j))
                            {
                                path.Add(Tuple.Create(r, j));
                                Dfs(r, j, false);
                                if (found) return;
                                path.RemoveAt(path.Count - 1);
                            }
                        }
                    }
                }
                else
                {
                    for (int i = 0; i < m; i++)
                    {
                        if (i == r) continue;
                        if (basis[i, c] || (i == startR && c == startC))
                        {
                            if (!path.Any(p => p.Item1 == i && p.Item2 == c))
                            {
                                path.Add(Tuple.Create(i, c));
                                Dfs(i, c, true);
                                if (found) return;
                                path.RemoveAt(path.Count - 1);
                            }
                        }
                    }
                }
            }

            for (int j = 0; j < n; j++)
            {
                if (j != startC && basis[startR, j])
                {
                    path.Add(Tuple.Create(startR, j));
                    Dfs(startR, j, false);
                    if (found) return path;
                    path.RemoveAt(path.Count - 1);
                }
            }
            return null;
        }
    }
}