namespace PROJEKALPROGDRAFT.Models;

public class FuzzyInputData
{
    public string FloorName { get; set; } = "";

    // Sensor ADXL345
    public double VibrationG { get; set; }

    // Inclinometer module
    public double TiltDegree { get; set; }

    // Linear potentiometer sebagai crack width sensor
    public double CrackWidthMm { get; set; }

    public string FieldNote { get; set; } = "";
}