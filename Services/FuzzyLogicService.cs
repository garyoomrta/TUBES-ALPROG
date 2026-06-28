using PROJEKALPROGDRAFT.Models;

namespace PROJEKALPROGDRAFT.Services;

public class FuzzyLogicService
{
    public FuzzyResult Evaluate(FuzzyInputData input)
    {
        double vibration = Math.Abs(input.VibrationG);
        double tilt = Math.Abs(input.TiltDegree);
        double crack = Math.Max(0, input.CrackWidthMm);

        // ===============================
        // MEMBERSHIP FUNCTION GETARAN
        // Satuan: g
        // ===============================

        double vibrationLow = Trapezoid(vibration, 0.00, 0.00, 0.02, 0.04);
        double vibrationMedium = Triangle(vibration, 0.03, 0.07, 0.12);
        double vibrationHigh = Trapezoid(vibration, 0.10, 0.15, 1.00, 1.00);

        // ===============================
        // MEMBERSHIP FUNCTION KEMIRINGAN
        // Satuan: derajat
        // ===============================

        double tiltNormal = Trapezoid(tilt, 0.00, 0.00, 0.20, 0.50);
        double tiltLight = Triangle(tilt, 0.30, 0.80, 1.30);
        double tiltSevere = Trapezoid(tilt, 1.00, 1.50, 10.00, 10.00);

        // ===============================
        // MEMBERSHIP FUNCTION RETAKAN
        // Satuan: mm
        // ===============================

        double crackSmall = Trapezoid(crack, 0.00, 0.00, 0.30, 0.50);
        double crackMedium = Triangle(crack, 0.30, 0.80, 1.30);
        double crackLarge = Trapezoid(crack, 1.00, 1.50, 20.00, 20.00);

        // ===============================
        // FUZZY RULES
        // ===============================

        var activeRules = new List<string>();

        double ruleSafe1 = Min(vibrationLow, tiltNormal, crackSmall);
        AddRule(activeRules, ruleSafe1, "Getaran rendah, kemiringan normal, dan retakan kecil → AMAN");

        double ruleWarning1 = vibrationMedium;
        AddRule(activeRules, ruleWarning1, "Getaran sedang → WASPADA");

        double ruleWarning2 = tiltLight;
        AddRule(activeRules, ruleWarning2, "Kemiringan ringan → WASPADA");

        double ruleWarning3 = crackMedium;
        AddRule(activeRules, ruleWarning3, "Retakan sedang → WASPADA");

        double ruleWarning4 = Min(vibrationMedium, tiltLight);
        AddRule(activeRules, ruleWarning4, "Getaran sedang dan kemiringan ringan → WASPADA");

        double ruleWarning5 = Min(tiltLight, crackMedium);
        AddRule(activeRules, ruleWarning5, "Kemiringan ringan dan retakan sedang → WASPADA");

        double ruleDanger1 = vibrationHigh;
        AddRule(activeRules, ruleDanger1, "Getaran tinggi → BAHAYA");

        double ruleDanger2 = tiltSevere;
        AddRule(activeRules, ruleDanger2, "Kemiringan berat → BAHAYA");

        double ruleDanger3 = crackLarge;
        AddRule(activeRules, ruleDanger3, "Retakan besar → BAHAYA");

        double ruleDanger4 = Min(vibrationHigh, tiltLight);
        AddRule(activeRules, ruleDanger4, "Getaran tinggi dan kemiringan ringan → BAHAYA");

        double ruleDanger5 = Min(tiltSevere, crackMedium);
        AddRule(activeRules, ruleDanger5, "Kemiringan berat dan retakan sedang → BAHAYA");

        double ruleDanger6 = Min(vibrationMedium, crackLarge);
        AddRule(activeRules, ruleDanger6, "Getaran sedang dan retakan besar → BAHAYA");

        double safeStrength = ruleSafe1;

        double warningStrength = Max(
            ruleWarning1,
            ruleWarning2,
            ruleWarning3,
            ruleWarning4,
            ruleWarning5
        );

        double dangerStrength = Max(
            ruleDanger1,
            ruleDanger2,
            ruleDanger3,
            ruleDanger4,
            ruleDanger5,
            ruleDanger6
        );

        // ===============================
        // DEFUZZIFICATION
        // Weighted average sederhana
        // ===============================

        double numerator =
            safeStrength * 20 +
            warningStrength * 55 +
            dangerStrength * 85;

        double denominator =
            safeStrength +
            warningStrength +
            dangerStrength;

        double riskScore = denominator <= 0 ? 0 : numerator / denominator;
        riskScore = Math.Clamp(riskScore, 0, 100);

        string status;
        string riskLevel;
        bool needEvacuation;
        string publicInstruction;
        string technicianAction;

        if (riskScore <= 30)
        {
            status = "AMAN";
            riskLevel = "Rendah";
            needEvacuation = false;

            publicInstruction =
                "AKSI UTAMA:\n" +
                "TETAP TENANG DAN LANJUTKAN AKTIVITAS SECARA NORMAL.\n\n" +
                "Status bangunan berada pada kategori AMAN. Data getaran, kemiringan, dan retakan masih berada pada batas rendah berdasarkan evaluasi sistem.\n\n" +
                "Alur tindakan penghuni:\n" +
                "1. Tetap tenang dan pantau informasi terbaru dari dashboard.\n" +
                "2. Jangan memasuki area yang diberi tanda pembatas.\n" +
                "3. Laporkan retakan baru, suara struktur tidak normal, bau gas, percikan listrik, atau kerusakan visual kepada staff.\n" +
                "4. Kenali jalur evakuasi dan titik kumpul terdekat.\n" +
                "5. Tetap ikuti arahan petugas apabila status berubah.";

            technicianAction =
                "AKSI TEKNISI:\n" +
                "SIMPAN DATA BASELINE DAN LANJUTKAN PEMANTAUAN.\n\n" +
                "Tindakan teknisi:\n" +
                "1. Simpan nilai sensor sebagai data kondisi normal.\n" +
                "2. Pastikan ADXL345, inclinometer, dan sensor retakan tetap aktif dan stabil.\n" +
                "3. Periksa kondisi pemasangan sensor secara berkala.\n" +
                "4. Dokumentasikan kondisi struktur yang masih aman.\n" +
                "5. Gunakan data ini sebagai pembanding jika terjadi perubahan status.";
        }
        else if (riskScore <= 60)
        {
            status = "WASPADA";
            riskLevel = "Sedang";
            needEvacuation = false;

            publicInstruction =
                "AKSI UTAMA:\n" +
                "HINDARI LANTAI ATAU AREA RAWAN YANG DITANDAI SISTEM.\n\n" +
                "Status bangunan berada pada kategori WASPADA. Sistem mendeteksi adanya peningkatan parameter risiko pada lantai tertentu. Penghuni tidak perlu panik, tetapi harus meningkatkan kewaspadaan.\n\n" +
                "Alur tindakan penghuni:\n" +
                "1. Tetap tenang dan jangan panik.\n" +
                "2. Hindari lantai atau area rawan yang muncul pada dashboard.\n" +
                "3. Siapkan barang penting seperlunya, jangan membawa barang berat.\n" +
                "4. Ikuti instruksi staff atau petugas lantai.\n" +
                "5. Jangan menggunakan lift apabila ada instruksi evakuasi.\n" +
                "6. Jauhi area retakan, kaca besar, plafon rusak, rak tinggi, dan area yang berpotensi runtuh.\n" +
                "7. Bersiap menuju tangga darurat jika status meningkat menjadi BAHAYA.";

            technicianAction =
                "AKSI TEKNISI:\n" +
                "LAKUKAN INSPEKSI LAPANGAN DAN VALIDASI SENSOR.\n\n" +
                "Tindakan teknisi:\n" +
                "1. Validasi ulang nilai sensor pada lantai rawan.\n" +
                "2. Periksa elemen struktur di sekitar titik sensor.\n" +
                "3. Periksa apakah nilai getaran, kemiringan, atau retakan meningkat dari baseline.\n" +
                "4. Dokumentasikan retakan, perubahan kemiringan, atau getaran abnormal.\n" +
                "5. Perbarui catatan teknisi di dashboard.\n" +
                "6. Rekomendasikan pembatasan area jika terdapat indikasi risiko visual.\n" +
                "7. Laporkan hasil inspeksi kepada staff.";
        }
        else
        {
            status = "BAHAYA";
            riskLevel = "Tinggi";
            needEvacuation = true;

            publicInstruction =
                "AKSI UTAMA:\n" +
                "EVAKUASI SEKARANG MELALUI JALUR AMAN.\n\n" +
                "Status bangunan berada pada kategori BAHAYA. Sistem mendeteksi indikasi risiko struktural tinggi pada satu atau beberapa lantai. Penghuni harus segera mengikuti prosedur evakuasi.\n\n" +
                "Alur evakuasi penghuni:\n" +
                "1. Tetap tenang dan ikuti arahan petugas.\n" +
                "2. Lindungi kepala dari benda jatuh.\n" +
                "3. Bergerak menuju tangga darurat terdekat.\n" +
                "4. Jangan menggunakan lift.\n" +
                "5. Jangan berlari, jangan mendorong, dan jangan kembali mengambil barang.\n" +
                "6. Bantu penghuni lain jika aman dilakukan.\n" +
                "7. Bergerak menuju titik kumpul.\n" +
                "8. Jangan masuk kembali ke gedung sebelum ada pernyataan aman dari staff dan teknisi.";

            technicianAction =
                "AKSI TEKNISI:\n" +
                "PERIKSA STRUKTUR UTAMA DAN REKOMENDASIKAN PEMBATASAN AKSES.\n\n" +
                "Tindakan teknisi:\n" +
                "1. Segera periksa lantai yang berstatus BAHAYA.\n" +
                "2. Validasi sensor getaran, kemiringan, dan retakan.\n" +
                "3. Periksa kolom, balok, sambungan utama, dan area retakan.\n" +
                "4. Dokumentasikan bukti visual dan nilai pengukuran ulang.\n" +
                "5. Rekomendasikan penutupan area jika ditemukan indikasi bahaya.\n" +
                "6. Koordinasikan hasil inspeksi dengan staff.\n" +
                "7. Jangan izinkan akses kembali sebelum area dinilai aman.\n" +
                "8. Update status bangunan setelah inspeksi selesai.";
        }

        string dominantVibrationCategory = GetDominantCategory(
            ("Rendah", vibrationLow),
            ("Sedang", vibrationMedium),
            ("Tinggi", vibrationHigh)
        );

        string dominantTiltCategory = GetDominantCategory(
            ("Normal", tiltNormal),
            ("Miring Ringan", tiltLight),
            ("Miring Berat", tiltSevere)
        );

        string dominantCrackCategory = GetDominantCategory(
            ("Kecil", crackSmall),
            ("Sedang", crackMedium),
            ("Besar", crackLarge)
        );

        // Tambahan arahan teknisi berdasarkan kategori sensor paling dominan secara fisik
        technicianAction += "\n\n" + BuildSensorSpecificTechnicianAction(
            dominantVibrationCategory,
            dominantTiltCategory,
            dominantCrackCategory
        );

        return new FuzzyResult
        {
            RiskScore = Math.Round(riskScore, 2),
            Status = status,
            RiskLevel = riskLevel,
            NeedEvacuation = needEvacuation,
            PublicInstruction = publicInstruction,
            TechnicianAction = technicianAction,
            VibrationCategory = dominantVibrationCategory,
            TiltCategory = dominantTiltCategory,
            CrackCategory = dominantCrackCategory,
            SafeStrength = Math.Round(safeStrength, 3),
            WarningStrength = Math.Round(warningStrength, 3),
            DangerStrength = Math.Round(dangerStrength, 3),
            ActiveRules = activeRules
        };
    }

    private static string BuildSensorSpecificTechnicianAction(
        string vibrationCategory,
        string tiltCategory,
        string crackCategory)
    {
        var actions = new List<string>();

        if (vibrationCategory == "Tinggi")
        {
            actions.Add(
                "PRIORITAS GETARAN:\n" +
                "1. Periksa posisi dan kekencangan pemasangan ADXL345.\n" +
                "2. Pastikan sensor tidak longgar, bergeser, atau terkena noise mekanik.\n" +
                "3. Bandingkan nilai getaran antar lantai.\n" +
                "4. Periksa sambungan balok-kolom dan elemen struktur di lantai terkait.\n" +
                "5. Jika getaran tetap tinggi setelah validasi, rekomendasikan pembatasan akses sementara."
            );
        }
        else if (vibrationCategory == "Sedang")
        {
            actions.Add(
                "PRIORITAS GETARAN:\n" +
                "1. Pantau getaran secara berkala.\n" +
                "2. Bandingkan nilai getaran dengan data baseline.\n" +
                "3. Lakukan pengukuran ulang jika nilai mulai meningkat."
            );
        }

        if (tiltCategory == "Miring Berat")
        {
            actions.Add(
                "PRIORITAS KEMIRINGAN:\n" +
                "1. Validasi nilai inclinometer dengan pengukuran ulang.\n" +
                "2. Pastikan modul inclinometer terpasang kuat pada elemen struktur.\n" +
                "3. Bandingkan nilai kemiringan dengan baseline awal.\n" +
                "4. Periksa kolom, balok, sambungan utama, dan area struktur terdekat.\n" +
                "5. Jika kemiringan terus bertambah, rekomendasikan evakuasi atau pembatasan akses."
            );
        }
        else if (tiltCategory == "Miring Ringan")
        {
            actions.Add(
                "PRIORITAS KEMIRINGAN:\n" +
                "1. Lakukan pemantauan sudut kemiringan secara berkala.\n" +
                "2. Pastikan sensor tidak bergeser dari posisi pemasangan.\n" +
                "3. Periksa apakah perubahan kemiringan terjadi pada satu lantai atau beberapa lantai."
            );
        }

        if (crackCategory == "Besar")
        {
            actions.Add(
                "PRIORITAS RETAKAN:\n" +
                "1. Periksa lokasi retakan secara visual.\n" +
                "2. Pastikan linear potentiometer terpasang melintasi retakan dengan benar.\n" +
                "3. Ukur ulang lebar retakan menggunakan alat ukur manual.\n" +
                "4. Tentukan apakah retakan berada pada elemen struktural atau non-struktural.\n" +
                "5. Jika retakan melebar cepat, rekomendasikan pembatasan akses."
            );
        }
        else if (crackCategory == "Sedang")
        {
            actions.Add(
                "PRIORITAS RETAKAN:\n" +
                "1. Pantau perkembangan lebar retakan.\n" +
                "2. Periksa apakah terdapat retakan baru di sekitar area tersebut.\n" +
                "3. Dokumentasikan retakan melalui foto dan catatan teknisi."
            );
        }

        if (actions.Count == 0)
        {
            return
                "PRIORITAS SENSOR:\n" +
                "Tidak ada parameter sensor yang dominan pada level tinggi. Lanjutkan monitoring berkala dan gunakan data sebagai baseline.";
        }

        return string.Join("\n\n", actions);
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

    private static double Min(params double[] values)
    {
        return values.Min();
    }

    private static double Max(params double[] values)
    {
        return values.Max();
    }

    private static void AddRule(List<string> rules, double strength, string text)
    {
        if (strength > 0.05)
        {
            rules.Add($"{text} | Aktivasi: {strength:0.00}");
        }
    }

    private static string GetDominantCategory(params (string Label, double Value)[] categories)
    {
        return categories
            .OrderByDescending(x => x.Value)
            .First()
            .Label;
    }
}