using System;

namespace EditMizApp.Services
{
    /// <summary>
    /// Utility class for converting turbulence values between DCS mission file format and knots
    /// </summary>
    public static class TurbulenceConverter
    {
        /// <summary>
        /// Conversion factor from knots to m/s (1 knot = 0.514444 m/s)
        /// </summary>
        private const double KnotsToMs = 0.514444;
        
        /// <summary>
        /// DCS stores turbulence in decimeters per second (dm/s = m/s × 10)
        /// </summary>
        private const double MsToDms = 10.0;

        /// <summary>
        /// Converts turbulence from knots to DCS mission file format (dm/s)
        /// Formula: knots → m/s → dm/s (m/s × 10)
        /// </summary>
        /// <param name="knots">Turbulence value in knots</param>
        /// <returns>Turbulence value in DCS mission file format (dm/s)</returns>
        public static double SavedFromKnots(double knots)
        {
            // Convert knots to m/s, then to dm/s (m/s × 10)
            double ms = knots * KnotsToMs;
            double dms = ms * MsToDms;
            return Math.Round(dms, 2);
        }

        /// <summary>
        /// Converts turbulence from DCS mission file format (dm/s) to knots
        /// Formula: dm/s → m/s → knots
        /// </summary>
        /// <param name="saved">Turbulence value in DCS mission file format (dm/s)</param>
        /// <returns>Turbulence value in knots</returns>
        public static double KnotsFromSaved(double saved)
        {
            // Convert dm/s to m/s, then to knots
            double ms = saved / MsToDms;
            double knots = ms / KnotsToMs;
            return Math.Round(knots, 2);
        }

        /// <summary>
        /// Test method to verify conversion accuracy with known values
        /// </summary>
        /// <returns>True if all test cases pass</returns>
        public static bool RunConversionTests()
        {
            // Calculate expected values for testing
            // 3 knots → m/s: 3 * 0.514444 = 1.543332 m/s → dm/s: 1.543332 * 10 = 15.43332
            // 10 knots → m/s: 10 * 0.514444 = 5.14444 m/s → dm/s: 5.14444 * 10 = 51.4444
            
            var test1Saved = SavedFromKnots(3.0);
            var test1Knots = KnotsFromSaved(test1Saved);
            bool test1Pass = Math.Abs(test1Saved - 15.43) < 0.1 && Math.Abs(test1Knots - 3.0) < 0.1;

            var test2Saved = SavedFromKnots(10.0);
            var test2Knots = KnotsFromSaved(test2Saved);
            bool test2Pass = Math.Abs(test2Saved - 51.44) < 0.1 && Math.Abs(test2Knots - 10.0) < 0.1;

            // Test case 3: 0 knots should be 0
            var test3Saved = SavedFromKnots(0.0);
            var test3Knots = KnotsFromSaved(0.0);
            bool test3Pass = test3Saved == 0.0 && test3Knots == 0.0;

            // Test case 4: Maximum value (11.6 knots)
            var test4Saved = SavedFromKnots(11.6);
            var test4Knots = KnotsFromSaved(test4Saved);
            bool test4Pass = Math.Abs(test4Knots - 11.6) < 0.1;

            // Log test results for debugging
            System.Diagnostics.Debug.WriteLine($"Turbulence Conversion Tests (dm/s format):");
            System.Diagnostics.Debug.WriteLine($"Test 1 (3 kt): saved={test1Saved:F2} dm/s, knots={test1Knots:F2}, pass={test1Pass}");
            System.Diagnostics.Debug.WriteLine($"Test 2 (10 kt): saved={test2Saved:F2} dm/s, knots={test2Knots:F2}, pass={test2Pass}");
            System.Diagnostics.Debug.WriteLine($"Test 3 (0 kt): saved={test3Saved:F2} dm/s, knots={test3Knots:F2}, pass={test3Pass}");
            System.Diagnostics.Debug.WriteLine($"Test 4 (11.6 kt): saved={test4Saved:F2} dm/s, knots={test4Knots:F2}, pass={test4Pass}");

            return test1Pass && test2Pass && test3Pass && test4Pass;
        }

        /// <summary>
        /// Gets a lookup table of common turbulence values for testing/reference
        /// </summary>
        /// <returns>String representation of the lookup table</returns>
        public static string GetLookupTable()
        {
            var table = "Turbulence Conversion Lookup Table (dm/s format):\n";
            table += "Knots\tDCS Format (dm/s)\n";
            table += "-----\t-----------------\n";
            
            for (double knots = 0; knots <= 11.6; knots += 0.2)
            {
                var saved = SavedFromKnots(knots);
                table += $"{knots:F1}\t{saved:F2}\n";
            }

            return table;
        }
    }
}
