using System.Text.RegularExpressions;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Tingkat grafis awal menurut GPU dan RAM HP, dipakai hanya selama pengguna belum memilih sendiri di menu.
    /// Ragu-ragu → pilih yang lebih ringan: grafis bisa dinaikkan dari menu, tetapi kesan pertama yang tersendat tidak bisa diulang.
    /// </summary>
    public static class DeviceTier
    {
        public static GraphicsTier Choose(bool mobile, string gpu, int memoryMb)
        {
            if (!mobile) return GraphicsTier.High;
            if (memoryMb <= 3072) return GraphicsTier.Low;
            var tier = FromGpu((gpu ?? "").ToLowerInvariant(), memoryMb);
            // RAM 4 GB: tekstur 4K dan MSAA 4× terlalu berat walaupun GPU-nya kuat.
            return memoryMb <= 4096 && tier == GraphicsTier.High ? GraphicsTier.Medium : tier;
        }

        private static GraphicsTier FromGpu(string gpu, int memoryMb)
        {
            if (gpu.Contains("xclipse") || gpu.Contains("immortalis") || gpu.Contains("apple")) return GraphicsTier.High;
            int n = Number(gpu, @"adreno\D*(\d{3})");
            if (n > 0)
            {
                if (n < 512 || n == 702) return GraphicsTier.Low;                        // 308, 505, 506, 509
                if (n < 630 || n == 710 || n == 720 || n == 810) return GraphicsTier.Medium;   // 610 (Snapdragon 680), 618, 619
                return GraphicsTier.High;                                               // 630, 642L, 730, 740, 830
            }
            n = Number(gpu, @"mali-g(\d+)");
            if (n > 0)
            {
                if (n <= 51 || n == 310) return GraphicsTier.Low;
                if (n <= 72 || n == 510 || n == 615) return GraphicsTier.Medium;         // G52, G57 (Helio G99), G68, G72
                return GraphicsTier.High;                                               // G76, G77, G610, G710
            }
            if (gpu.Contains("mali")) return GraphicsTier.Low;                           // Mali-4xx dan Mali-T
            if (gpu.Contains("powervr"))                                                 // GE8320 = Helio P35
                return gpu.Contains("gm9") || gpu.Contains("bxm") || gpu.Contains("dxt") ? GraphicsTier.Medium : GraphicsTier.Low;
            return memoryMb >= 7000 ? GraphicsTier.High : GraphicsTier.Medium;   // GPU belum dikenal
        }

        private static int Number(string text, string pattern)
        {
            var m = Regex.Match(text, pattern);
            return m.Success ? int.Parse(m.Groups[1].Value) : 0;
        }
    }
}
