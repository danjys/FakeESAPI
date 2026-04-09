using System;
using System.Collections.Generic;
using System.Linq;

namespace FakeEsapi
{
    // ------------------- PATIENT -------------------
    public class Patient
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public List<Course> Courses { get; set; } = new List<Course>();

        public double TotalDose() =>
            Courses.SelectMany(c => c.Plans).Sum(p => p.Dose);

        public IEnumerable<Structure> AllStructures() =>
            Courses.SelectMany(c => c.Plans).SelectMany(p => p.Structures);
    }

    // ------------------- COURSE -------------------
    public class Course
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public List<PlanSetup> Plans { get; set; } = new List<PlanSetup>();
    }

    // ------------------- PLAN -------------------
    public class PlanSetup
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public double Dose { get; set; } = 0;
        public List<Structure> Structures { get; set; } = new List<Structure>();
        public List<Beam> Beams { get; set; } = new List<Beam>();
    }

    // ------------------- STRUCTURE -------------------
    public class Structure
    {
        public string Name { get; set; } = "";
        public double Volume { get; set; } = 0;
        public DVH DVH { get; set; } = new DVH();
        public List<Structure> OverlappingStructures { get; set; } = new List<Structure>();

        public void AddOverlap(Structure other)
        {
            if (!OverlappingStructures.Contains(other))
                OverlappingStructures.Add(other);
        }
    }

    // ------------------- BEAM -------------------
    public class Beam
    {
        public string Name { get; set; } = "";
        public double MU { get; set; } = 0;
        public double Energy { get; set; } = 0;
    }

    // ------------------- DVH -------------------
    public class DVH
    {
        public List<(double Dose, double VolumePercent)> VolumeDosePoints { get; set; } = new List<(double, double)>();

        public static DVH GenerateRandomDVH(double structureVolume, double maxDose)
        {
            var dvh = new DVH();
            Random rnd = new Random();
            double volume = 100;

            for (int i = 0; i <= 100; i++)
            {
                double dose = maxDose * i / 100.0;
                double volumePercent = Math.Max(0, volume + rnd.NextDouble() * 10 - 5);
                dvh.VolumeDosePoints.Add((dose, volumePercent));
                volume -= rnd.NextDouble() * 1.5;
            }
            return dvh;
        }

        public double MaxDose() => VolumeDosePoints.Max(v => v.Dose);
        public double MeanDose() => VolumeDosePoints.Average(v => v.Dose);
        public double Vx(double doseThreshold) => VolumeDosePoints.FirstOrDefault(v => v.Dose >= doseThreshold).VolumePercent;
        public double DoseAtVolumePercent(double volumePercent) => VolumeDosePoints.FirstOrDefault(v => v.VolumePercent <= volumePercent).Dose;
    }

    // ------------------- EXTENSIONS -------------------
    public static class DVHExtensions
    {
        public static DVH GetCumulativeDVH(this IEnumerable<Structure> structures, string structureName)
        {
            var dvhList = structures
                .Where(s => s.Name == structureName)
                .Select(s => s.DVH.VolumeDosePoints)
                .ToList();

            if (!dvhList.Any()) return new DVH();

            var cumulative = new DVH();
            for (int i = 0; i < dvhList[0].Count; i++)
            {
                double dose = dvhList[0][i].Dose;
                double volume = dvhList.Sum(d => d[i].VolumePercent) / dvhList.Count;
                cumulative.VolumeDosePoints.Add((dose, volume));
            }
            return cumulative;
        }
    }

    public static class EsapiHelpers
    {
        public static Structure? GetStructureByName(this IEnumerable<PlanSetup> plans, string name) =>
            plans.SelectMany(p => p.Structures).FirstOrDefault(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        public static IEnumerable<PlanSetup> GetPlansForCourse(this Course course) => course.Plans;

        public static DVH GetCumulativeDVH(this Patient patient, string structureName) =>
            patient.Courses.SelectMany(c => c.Plans)
                .SelectMany(p => p.Structures)
                .Where(s => s.Name == structureName)
                .GetCumulativeDVH(structureName);

        public static IEnumerable<Structure> GetOARs(this Patient patient) =>
            patient.AllStructures().Where(s => !s.Name.Contains("PTV"));
    }

    // ------------------- SAMPLE PATIENT LIBRARY -------------------
    public static class SamplePatientLibrary
    {
        public static List<Patient> LoadSamplePatients()
        {
            var patients = new List<Patient>();

            for (int i = 1; i <= 5; i++)
            {
                var patient = new Patient
                {
                    Id = $"P{i:D3}",
                    Name = $"Patient {i}",
                    Courses = new List<Course>()
                };

                // 2 courses per patient
                for (int c = 1; c <= 2; c++)
                {
                    var course = new Course
                    {
                        Id = Guid.NewGuid().ToString(),
                        Name = $"Course {c}",
                        Plans = new List<PlanSetup>()
                    };

                    // 2 plans per course
                    for (int p = 1; p <= 2; p++)
                    {
                        var plan = new PlanSetup
                        {
                            Id = Guid.NewGuid().ToString(),
                            Name = $"Plan {p}",
                            Dose = 70 + i * 2 + p, // varying dose
                            Structures = new List<Structure>
                            {
                                new Structure { Name="PTV", Volume=150, DVH=DVH.GenerateRandomDVH(150, 78) },
                                new Structure { Name="Bladder", Volume=80, DVH=DVH.GenerateRandomDVH(80, 50) },
                                new Structure { Name="Rectum", Volume=60, DVH=DVH.GenerateRandomDVH(60, 40) }
                            },
                            Beams = new List<Beam>
                            {
                                new Beam { Name="Beam1", Energy=6, MU=200 },
                                new Beam { Name="Beam2", Energy=6, MU=200 }
                            }
                        };
                        course.Plans.Add(plan);
                    }
                    patient.Courses.Add(course);
                }

                patients.Add(patient);
            }

            return patients;
        }
    }
}