using System;
using System.Linq;
using FakeEsapi;

class Program
{
    static void Main()
    {
        var patients = SamplePatientLibrary.LoadSamplePatients();

        foreach (var patient in patients)
        {
            Console.WriteLine($"\nPatient: {patient.Name} ({patient.Id}) - Total Dose: {patient.TotalDose():F1} Gy");

            foreach (var course in patient.Courses)
            {
                Console.WriteLine($"  Course: {course.Name} ({course.Id})");

                foreach (var plan in course.Plans)
                {
                    Console.WriteLine($"    Plan: {plan.Name} ({plan.Id}) - Dose: {plan.Dose:F1} Gy");

                    foreach (var structure in plan.Structures)
                    {
                        Console.WriteLine($"      Structure: {structure.Name} - Volume: {structure.Volume} cc");
                        Console.WriteLine($"        Max Dose: {structure.DVH.MaxDose():F1} Gy");
                        Console.WriteLine($"        Mean Dose: {structure.DVH.MeanDose():F1} Gy");
                        Console.WriteLine($"        V50: {structure.DVH.Vx(50):F1}%");
                        Console.WriteLine($"        Dose at 30% volume: {structure.DVH.DoseAtVolumePercent(30):F1} Gy");
                    }

                    foreach (var beam in plan.Beams)
                        Console.WriteLine($"      Beam: {beam.Name} - Energy: {beam.Energy} MV, MU: {beam.MU}");
                }

                // Example cumulative DVH
                var cumDVH = patient.GetCumulativeDVH("PTV");
                Console.WriteLine($"    Cumulative DVH for PTV - Max Dose: {cumDVH.MaxDose():F1}, Mean Dose: {cumDVH.MeanDose():F1}");
            }

            // OARs with V50>10%
            var oars = patient.GetOARs().Where(o => o.DVH.Vx(50) > 10);
            Console.WriteLine("  OARs with V50>10%: " + string.Join(", ", oars.Select(o => o.Name)));
        }
    }
}