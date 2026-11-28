using System;
using System.Collections.Generic;
using System.Linq;

namespace WpfApp1.Models
{
    public class TransportResult
    {
        public double[,] InitialAllocation { get; set; } = new double[0, 0];
        public double[,] Allocation { get; set; } = new double[0, 0];
        public double[,] BalancedCosts { get; set; } = new double[0, 0];
        public double[] BalancedSupply { get; set; } = new double[0];
        public double[] BalancedDemand { get; set; } = new double[0];
        public double InitialCost { get; set; }
        public double TotalCost { get; set; }
        public string InfoNote { get; set; } = string.Empty;
        public int OptimizationIterations { get; set; }
        public bool IsOptimized { get; set; }
        public int DummyRowIndex { get; set; } = -1;
        public int DummyColIndex { get; set; } = -1;
    }

    internal static class TransportSolver
    {
        private const double Eps = 1e-7;

        private struct CellPos : IEquatable<CellPos>
        {
            public int R;
            public int C;

            public CellPos(int r, int c)
            {
                R = r;
                C = c;
            }

            public bool Equals(CellPos other)
            {
                return R == other.R && C == other.C;
            }

            public override bool Equals(object obj)
            {
                return obj is CellPos other && Equals(other);
            }

            public override int GetHashCode()
            {
                return (R * 397) ^ C;
            }
        }

        private class BalanceData
        {
            public double[] Supply;
            public double[] Demand;
            public double[,] Costs;
            public string Note;
            public int DummyRow;
            public int DummyCol;
        }

        public static TransportResult Solve(double[] supply, double[] demand, double[,] costs, bool useMinElement, bool optimizeModi)
        {
            var bal = Balance(supply, demand, costs);
            double[] s = bal.Supply;
            double[] d = bal.Demand;
            double[,] c = bal.Costs;
            int m = s.Length, n = d.Length;

            var basis = new bool[m, n];
            var alloc = useMinElement
                ? BuildMinElement(s, d, c, basis, bal.DummyRow, bal.DummyCol)
                : BuildNorthWest(s, d, basis);

            var initialAlloc = (double[,])alloc.Clone();
            double initialCost = CalcCost(alloc, c);
            int iterations = 0;

            if (optimizeModi)
            {
                iterations = OptimizeByPotentials(alloc, c, basis);
            }

            double finalCost = CalcCost(alloc, c);
            string optText = optimizeModi
                ? $" Оптимизация методом потенциалов: итераций — {iterations}, улучшение с {initialCost:0.##} до {finalCost:0.##}."
                : "";

            return new TransportResult
            {
                InitialAllocation = initialAlloc,
                Allocation = alloc,
                BalancedCosts = c,
                BalancedSupply = s,
                BalancedDemand = d,
                InitialCost = initialCost,
                TotalCost = finalCost,
                OptimizationIterations = iterations,
                IsOptimized = optimizeModi,
                DummyRowIndex = bal.DummyRow,
                DummyColIndex = bal.DummyCol,
                InfoNote = bal.Note + optText
            };
        }

        private static BalanceData Balance(double[] supply, double[] demand, double[,] costs)
        {
            double sumS = supply.Sum(), sumD = demand.Sum();
            int m = supply.Length, n = demand.Length;

            if (Math.Abs(sumS - sumD) < Eps)
            {
                return new BalanceData
                {
                    Supply = (double[])supply.Clone(),
                    Demand = (double[])demand.Clone(),
                    Costs = (double[,])costs.Clone(),
                    Note = "Задача закрытая.",
                    DummyRow = -1,
                    DummyCol = -1
                };
            }

            if (sumS > sumD)
            {
                double diff = sumS - sumD;
                var nd = new double[n + 1];
                Array.Copy(demand, nd, n);
                nd[n] = diff;
                var nc = new double[m, n + 1];
                for (int i = 0; i < m; i++)
                    for (int j = 0; j < n; j++) nc[i, j] = costs[i, j];

                return new BalanceData
                {
                    Supply = (double[])supply.Clone(),
                    Demand = nd,
                    Costs = nc,
                    Note = $"Добавлен фиктивный потребитель B{n + 1} ({diff:0.##}).",
                    DummyRow = -1,
                    DummyCol = n
                };
            }
            else
            {
                double diff = sumD - sumS;
                var ns = new double[m + 1];
                Array.Copy(supply, ns, m);
                ns[m] = diff;
                var nc = new double[m + 1, n];
                for (int i = 0; i < m; i++)
                    for (int j = 0; j < n; j++) nc[i, j] = costs[i, j];

                return new BalanceData
                {
                    Supply = ns,
                    Demand = (double[])demand.Clone(),
                    Costs = nc,
                    Note = $"Добавлен фиктивный поставщик A{m + 1} ({diff:0.##}).",
                    DummyRow = m,
                    DummyCol = -1
                };
            }
        }

        private static double[,] BuildNorthWest(double[] s, double[] d, bool[,] basis)
        {
            int m = s.Length, n = d.Length;
            var remS = (double[])s.Clone();
            var remD = (double[])d.Clone();
            var alloc = new double[m, n];

            int i = 0, j = 0;
            while (i < m && j < n)
            {
                double x = Math.Min(remS[i], remD[j]);
                alloc[i, j] = x;
                basis[i, j] = true;
                remS[i] -= x;
                remD[j] -= x;

                if (Math.Abs(remS[i]) < Eps && Math.Abs(remD[j]) < Eps)
                {
                    if (j + 1 < n) basis[i, j + 1] = true;
                    else if (i + 1 < m) basis[i + 1, j] = true;
                    i++; j++;
                }
                else if (Math.Abs(remS[i]) < Eps) i++;
                else j++;
            }
            return alloc;
        }

        private static double[,] BuildMinElement(double[] s, double[] d, double[,] c, bool[,] basis, int dummyRow, int dummyCol)
        {
            int m = s.Length, n = d.Length;
            var remS = (double[])s.Clone();
            var remD = (double[])d.Clone();
            var alloc = new double[m, n];
            var rClosed = new bool[m];
            var cClosed = new bool[n];
            int openRows = m, openCols = n;

            for (int step = 0; step < m + n - 1; step++)
            {
                int bi = -1, bj = -1;
                double minC = double.MaxValue;

                for (int i = 0; i < m; i++)
                {
                    if (rClosed[i] || i == dummyRow) continue;
                    for (int j = 0; j < n; j++)
                    {
                        if (cClosed[j] || j == dummyCol) continue;
                        if (c[i, j] < minC) { minC = c[i, j]; bi = i; bj = j; }
                    }
                }

                if (bi == -1)
                {
                    for (int i = 0; i < m; i++)
                    {
                        if (rClosed[i]) continue;
                        for (int j = 0; j < n; j++)
                        {
                            if (cClosed[j]) continue;
                            if (c[i, j] < minC) { minC = c[i, j]; bi = i; bj = j; }
                        }
                    }
                }

                if (bi == -1) break;

                double x = Math.Min(remS[bi], remD[bj]);
                alloc[bi, bj] = x;
                basis[bi, bj] = true;
                remS[bi] -= x;
                remD[bj] -= x;

                bool rowZero = Math.Abs(remS[bi]) < Eps;
                bool colZero = Math.Abs(remD[bj]) < Eps;

                if (rowZero && colZero)
                {
                    if (openRows >= openCols && openRows > 1)
                    {
                        rClosed[bi] = true;
                        openRows--;
                    }
                    else if (openCols > 1)
                    {
                        cClosed[bj] = true;
                        openCols--;
                    }
                    else
                    {
                        rClosed[bi] = true;
                        openRows--;
                    }
                }
                else if (rowZero)
                {
                    rClosed[bi] = true;
                    openRows--;
                }
                else
                {
                    cClosed[bj] = true;
                    openCols--;
                }
            }
            return alloc;
        }

        private static int OptimizeByPotentials(double[,] alloc, double[,] c, bool[,] basis)
        {
            int m = alloc.GetLength(0), n = alloc.GetLength(1);
            int iter = 0;

            while (iter < 1000)
            {
                EnsureNonDegenerate(basis, c);

                var u = new double?[m];
                var v = new double?[n];
                u[0] = 0;

                bool changed = true;
                while (changed)
                {
                    changed = false;
                    for (int i = 0; i < m; i++)
                        for (int j = 0; j < n; j++)
                        {
                            if (!basis[i, j]) continue;
                            if (u[i].HasValue && !v[j].HasValue) { v[j] = c[i, j] - u[i].Value; changed = true; }
                            else if (v[j].HasValue && !u[i].HasValue) { u[i] = c[i, j] - v[j].Value; changed = true; }
                        }
                }

                int enterI = -1, enterJ = -1;
                double minDelta = -Eps;

                for (int i = 0; i < m; i++)
                    for (int j = 0; j < n; j++)
                    {
                        if (basis[i, j] || !u[i].HasValue || !v[j].HasValue) continue;
                        double delta = c[i, j] - (u[i].Value + v[j].Value);
                        if (delta < minDelta)
                        {
                            minDelta = delta;
                            enterI = i;
                            enterJ = j;
                        }
                    }

                if (enterI == -1) break;

                var cycle = FindCycle(basis, enterI, enterJ);
                if (cycle == null || cycle.Count < 4) break;

                double theta = double.MaxValue;
                int leaveIdx = -1;
                for (int k = 1; k < cycle.Count; k += 2)
                {
                    var cell = cycle[k];
                    if (alloc[cell.R, cell.C] < theta)
                    {
                        theta = alloc[cell.R, cell.C];
                        leaveIdx = k;
                    }
                }

                for (int k = 0; k < cycle.Count; k++)
                {
                    var cell = cycle[k];
                    alloc[cell.R, cell.C] += (k % 2 == 0) ? theta : -theta;
                    if (Math.Abs(alloc[cell.R, cell.C]) < Eps) alloc[cell.R, cell.C] = 0;
                }

                basis[enterI, enterJ] = true;
                var leaveCell = cycle[leaveIdx];
                basis[leaveCell.R, leaveCell.C] = false;
                iter++;
            }

            return iter;
        }

        private static void EnsureNonDegenerate(bool[,] basis, double[,] c)
        {
            int m = basis.GetLength(0), n = basis.GetLength(1);
            int count = 0;
            for (int i = 0; i < m; i++)
                for (int j = 0; j < n; j++) if (basis[i, j]) count++;

            while (count < m + n - 1)
            {
                int bi = -1, bj = -1;
                double minC = double.MaxValue;
                for (int i = 0; i < m; i++)
                    for (int j = 0; j < n; j++)
                    {
                        if (basis[i, j]) continue;
                        if (c[i, j] < minC && FindCycle(basis, i, j) == null)
                        {
                            minC = c[i, j]; bi = i; bj = j;
                        }
                    }
                if (bi == -1) break;
                basis[bi, bj] = true;
                count++;
            }
        }

        private static List<CellPos> FindCycle(bool[,] basis, int startR, int startC)
        {
            int m = basis.GetLength(0), n = basis.GetLength(1);
            var path = new List<CellPos> { new CellPos(startR, startC) };

            bool Dfs(int r, int c, bool moveRow)
            {
                if (moveRow)
                {
                    for (int nc = 0; nc < n; nc++)
                    {
                        if (nc == c) continue;
                        var next = new CellPos(r, nc);
                        if (basis[r, nc] && !path.Contains(next))
                        {
                            path.Add(next);
                            if (Dfs(r, nc, false)) return true;
                            path.RemoveAt(path.Count - 1);
                        }
                    }
                }
                else
                {
                    for (int nr = 0; nr < m; nr++)
                    {
                        if (nr == r) continue;
                        if (nr == startR && c == startC && path.Count >= 4 && path.Count % 2 == 0)
                            return true;
                        var next = new CellPos(nr, c);
                        if (basis[nr, c] && !path.Contains(next))
                        {
                            path.Add(next);
                            if (Dfs(nr, c, true)) return true;
                            path.RemoveAt(path.Count - 1);
                        }
                    }
                }
                return false;
            }

            return Dfs(startR, startC, true) ? path : null;
        }

        private static double CalcCost(double[,] alloc, double[,] c)
        {
            double sum = 0;
            for (int i = 0; i < alloc.GetLength(0); i++)
                for (int j = 0; j < alloc.GetLength(1); j++)
                    sum += alloc[i, j] * c[i, j];
            return sum;
        }
    }
}
