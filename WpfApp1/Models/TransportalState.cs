using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WpfApp1.Models
{
    internal static class TransportState
    {
        public static int Rows { get; set; } = 3;
        public static int Cols { get; set; } = 5;

        public static double[,] Costs { get; set; } =
        {
            { 4, 8, 13, 2, 7},
            { 9, 4, 11, 9, 17 },
            { 3, 16, 10, 1, 4 }
        };

        public static double[] Supply { get; set; } = { 300, 250, 200 };
        public static double[] Demand { get; set; } = { 210, 150, 120, 135, 135 };
    }
}
