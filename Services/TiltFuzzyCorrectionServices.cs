namespace PROJEKALPROGDRAFT.Services;

public class TiltFuzzyCorrectionService
{
    public TiltCorrectionResult Evaluate(double tiltDegree)
    {
        double tilt = Math.Abs(tiltDegree);

        // ===============================
        // MEMBERSHIP FUNCTION KEMIRINGAN
        // Satuan: derajat
        // ===============================

        double normal = Trapezoid(tilt, 0.00, 0.00, 0.20, 0.50);
        double light = Triangle(tilt, 0.30, 0.80, 1.30);
        double severe = Trapezoid(tilt, 1.00, 1.50, 10.00, 10.00);

        // ===============================
        // KOREKSI RISIKO
        // ===============================
        // Normal       → tambahan risiko kecil / nol
        // Miring Ringan→ tambahan risiko sedang
        // Miring Berat → tambahan risiko besar

        double numerator =
            normal * 0 +
            light * 10 +
            severe * 25;

        double denominator = normal + light + severe;

        double riskAddition = denominator <= 0
            ? 0
            : numerator / denominator;

        riskAddition = Math.Clamp(riskAddition, 0, 30);

        string category = GetDominantCategory(
            ("Normal", normal),
            ("Miring Ringan", light),
            ("Miring Berat", severe)
        );

        string actionLevel;
        string explanation;
        string technicianAction;

        if (category == "Normal")
        {
            actionLevel = "Rendah";

            explanation =
                "Kemiringan struktur masih berada pada rentang normal. " +
                "Nilai inclinometer tidak memberikan koreksi risiko signifikan terhadap hasil ANN.";

            technicianAction =
                "TINDAKAN KEMIRINGAN:\n" +
                "1. Simpan nilai kemiringan sebagai data baseline.\n" +
                "2. Pastikan modul inclinometer tetap terpasang kuat.\n" +
                "3. Lanjutkan pemantauan berkala.";
        }
        else if (category == "Miring Ringan")
        {
            actionLevel = "Sedang";

            explanation =
                "Kemiringan berada pada kategori miring ringan. " +
                "Sistem menambahkan koreksi risiko karena terdapat indikasi perubahan posisi struktur yang perlu dipantau.";

            technicianAction =
                "TINDAKAN KEMIRINGAN:\n" +
                "1. Validasi ulang nilai inclinometer.\n" +
                "2. Pastikan sensor tidak bergeser dari posisi pemasangan.\n" +
                "3. Bandingkan nilai kemiringan dengan data baseline.\n" +
                "4. Periksa apakah kemiringan terjadi pada satu lantai atau beberapa lantai.\n" +
                "5. Laporkan hasil pengecekan kepada staff.";
        }
        else
        {
            actionLevel = "Tinggi";

            explanation =
                "Kemiringan berada pada kategori miring berat. " +
                "Sistem memberikan koreksi risiko besar karena kondisi ini dapat menunjukkan deformasi atau perubahan posisi struktur yang signifikan.";

            technicianAction =
                "TINDAKAN KEMIRINGAN:\n" +
                "1. Segera validasi nilai inclinometer dengan pengukuran ulang.\n" +
                "2. Periksa kolom, balok, sambungan utama, dan area struktur di lantai terkait.\n" +
                "3. Dokumentasikan perubahan sudut dan lokasi sensor.\n" +
                "4. Rekomendasikan pembatasan akses apabila kemiringan terus bertambah.\n" +
                "5. Koordinasikan hasil inspeksi dengan staff sebelum penghuni diizinkan masuk kembali.";
        }

        return new TiltCorrectionResult
        {
            TiltDegree = Math.Round(tiltDegree, 3),

            NormalStrength = Math.Round(normal, 3),
            LightStrength = Math.Round(light, 3),
            SevereStrength = Math.Round(severe, 3),

            TiltCategory = category,
            ActionLevel = actionLevel,

            RiskAddition = Math.Round(riskAddition, 2),

            Explanation = explanation,
            TechnicianAction = technicianAction
        };
    }

    private static double Triangle(double x, double a, double b, double c)
    {
        if (x <= a || x >= c)
            return 0;

        if (Math.Abs(x - b) < 0.000001)
            return 1;

        if (x > a && x < b)
            return (x - a) / (b - a);

        return (c - x) / (c - b);
    }

    private static double Trapezoid(double x, double a, double b, double c, double d)
    {
        if (x <= a || x >= d)
        {
            if (Math.Abs(x - a) < 0.000001 && Math.Abs(a - b) < 0.000001)
                return 1;

            if (Math.Abs(x - d) < 0.000001 && Math.Abs(c - d) < 0.000001)
                return 1;

            return 0;
        }

        if (x >= b && x <= c)
            return 1;

        if (x > a && x < b)
            return (x - a) / (b - a);

        return (d - x) / (d - c);
    }

    private static string GetDominantCategory(params (string Label, double Value)[] categories)
    {
        return categories
            .OrderByDescending(x => x.Value)
            .First()
            .Label;
    }
}

public class TiltCorrectionResult
{
    public double TiltDegree { get; set; }

    public double NormalStrength { get; set; }
    public double LightStrength { get; set; }
    public double SevereStrength { get; set; }

    public string TiltCategory { get; set; } = "";
    public string ActionLevel { get; set; } = "";

    public double RiskAddition { get; set; }

    public string Explanation { get; set; } = "";
    public string TechnicianAction { get; set; } = "";

    public string MembershipText =>
        $"Normal: {NormalStrength:0.000} | " +
        $"Miring Ringan: {LightStrength:0.000} | " +
        $"Miring Berat: {SevereStrength:0.000}";

    public string SummaryText =>
        $"Kemiringan: {TiltDegree:0.000}° | " +
        $"Kategori: {TiltCategory} | " +
        $"Level koreksi: {ActionLevel} | " +
        $"Tambahan risiko: +{RiskAddition:0.00}";
}