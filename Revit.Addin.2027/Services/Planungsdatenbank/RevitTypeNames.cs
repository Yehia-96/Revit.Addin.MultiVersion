// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Revit.Addin._2027.Services.Planungsdatenbank
{
    /// <summary>
    /// Revit's own English and German names of its disciplines and parameter types, by Revit's id without its version, so the
    /// Parameterliste's Disziplin and Datentyp can be written in either language whatever language Revit runs in.
    /// <para>
    /// Made from the files Revit 2024, 2026 and 2027 install, newest first: C:\Program Files\Common Files\Autodesk Shared\
    /// Revit Schemas &lt;year&gt;\Localization\spec\en-us and \de-DE, each file's "origin" and "name". A type Revit has and this
    /// table hasn't goes by the name the running Revit gives it.
    /// </para>
    /// </summary>
    internal static class RevitTypeNames
    {
        // Id, English, German. An id twice when a Revit year named it otherwise.
        private static readonly string[][] Table =
        {
            new[] { "autodesk.spec:discipline", "Common", "Allgemein" },
            new[] { "autodesk.spec:spec.bool", "Yes/No", "Ja/Nein" },
            new[] { "autodesk.spec:spec.enum", "Enumeration", "Aufzählung" },
            new[] { "autodesk.spec:spec.int64", "Integer", "Ganzzahl" },
            new[] { "autodesk.spec:spec.reference", "Reference", "Referenz" },
            new[] { "autodesk.spec:spec.string", "Text", "Text" },
            new[] { "autodesk.spec.aec:angle", "Angle", "Winkel" },
            new[] { "autodesk.spec.aec:area", "Area", "Fläche" },
            new[] { "autodesk.spec.aec:costPerArea", "Cost per Area", "Kosten pro Fläche" },
            new[] { "autodesk.spec.aec:decimalSheetLength", "Decimal Sheet Length", "Planlänge (Dezimalzahl)" },
            new[] { "autodesk.spec.aec:distance", "Distance", "Abstand" },
            new[] { "autodesk.spec.aec:doorEgress", "Door Egress", "Türausgang" },
            new[] { "autodesk.spec.aec:fillPattern", "Fill Pattern", "Füllmuster" },
            new[] { "autodesk.spec.aec:ionConcentration", "Ion Concentration", "Ion Concentration" },
            new[] { "autodesk.spec.aec:length", "Length", "Länge" },
            new[] { "autodesk.spec.aec:massDensity", "Mass Density", "Massendichte" },
            new[] { "autodesk.spec.aec:massEquivalent", "Mass Equivalent", "Entsprechende Masse" },
            new[] { "autodesk.spec.aec:massEquivalentPerUnitArea", "Mass Equivalent per Unit Area", "Entsprechende Masse pro Flächeneinheit" },
            new[] { "autodesk.spec.aec:massEquivalentPerUnitLength", "Mass Equivalent per Unit Length", "Entsprechende Masse pro Längeneinheit" },
            new[] { "autodesk.spec.aec:massEquivalentPerUnitMass", "Mass Equivalent per Unit Mass", "Entsprechende Masse pro Masseneinheit" },
            new[] { "autodesk.spec.aec:massEquivalentPerUnitPower", "Mass Equivalent per Unit Power", "Entsprechende Masse pro Leistungseinheit" },
            new[] { "autodesk.spec.aec:massEquivalentPerUnitVolume", "Mass Equivalent per Unit Volume", "Entsprechende Masse pro Volumeneinheit" },
            new[] { "autodesk.spec.aec:material", "Material", "Material" },
            new[] { "autodesk.spec.aec:molecularWeight", "Molecular Weight", "Molecular Weight" },
            new[] { "autodesk.spec.aec:multilineText", "Multiline Text", "Mehrzeiliger Text" },
            new[] { "autodesk.spec.aec:number", "Number", "Zahl" },
            new[] { "autodesk.spec.aec:numberOfPoles", "Number of Poles", "Anzahl der Pole" },
            new[] { "autodesk.spec.aec:rotationAngle", "Rotation Angle", "Drehwinkel" },
            new[] { "autodesk.spec.aec:sheetLength", "Sheet Length", "Planlänge" },
            new[] { "autodesk.spec.aec:siteAngle", "Site Angle", "Grundstückskante" },
            new[] { "autodesk.spec.aec:slope", "Slope", "Neigung" },
            new[] { "autodesk.spec.aec:spacingRuleJustify", "Spacing Rule Justify", "Abstandsregel Ausrichten" },
            new[] { "autodesk.spec.aec:spacingRuleLayout", "Spacing Rule Layout", "Abstandsregel Layout" },
            new[] { "autodesk.spec.aec:speed", "Speed", "Geschwindigkeit" },
            new[] { "autodesk.spec.aec:time", "Time", "Zeit" },
            new[] { "autodesk.spec.aec:volume", "Volume", "Volumen" },
            new[] { "autodesk.spec.aec.electrical:apparentPower", "Apparent Power", "Scheinleistung" },
            new[] { "autodesk.spec.aec.electrical:apparentPowerDensity", "Apparent Power Density", "Scheinleistungsdichte" },
            new[] { "autodesk.spec.aec.electrical:cableTraySize", "Cable Tray Size", "Kabeltrassendimension" },
            new[] { "autodesk.spec.aec.electrical:colorTemperature", "Color Temperature", "Farbtemperatur" },
            new[] { "autodesk.spec.aec.electrical:conduitSize", "Conduit Size", "Leerrohrdimension" },
            new[] { "autodesk.spec.aec.electrical:costRateEnergy", "Cost Rate Energy", "Kostensatz - Energie" },
            new[] { "autodesk.spec.aec.electrical:costRatePower", "Cost Rate Power", "Kostensatz - Leistung" },
            new[] { "autodesk.spec.aec.electrical:current", "Current", "Stromstärke" },
            new[] { "autodesk.spec.aec.electrical:demandFactor", "Demand Factor", "Gleichzeitigkeit" },
            new[] { "autodesk.spec.aec.electrical:efficacy", "Efficacy", "Wirkungsgrad" },
            new[] { "autodesk.spec.aec.electrical:frequency", "Frequency", "Frequenz" },
            new[] { "autodesk.spec.aec.electrical:illuminance", "Illuminance", "Beleuchtungsstärke" },
            new[] { "autodesk.spec.aec.electrical:loadClassification", "Load Classification", "Lastklassifizierung" },
            new[] { "autodesk.spec.aec.electrical:luminance", "Luminance", "Luminanz" },
            new[] { "autodesk.spec.aec.electrical:luminousFlux", "Luminous Flux", "Lichtstrom" },
            new[] { "autodesk.spec.aec.electrical:luminousIntensity", "Luminous Intensity", "Lichtstärke" },
            new[] { "autodesk.spec.aec.electrical:potential", "Electrical Potential", "Elektrisches Potenzial" },
            new[] { "autodesk.spec.aec.electrical:power", "Power", "Leistung" },
            new[] { "autodesk.spec.aec.electrical:powerDensity", "Power Density", "Leistungsdichte" },
            new[] { "autodesk.spec.aec.electrical:powerPerLength", "Power per Length", "Leistung pro Länge" },
            new[] { "autodesk.spec.aec.electrical:resistivity", "Electrical Resistivity", "Elektrischer Widerstand" },
            new[] { "autodesk.spec.aec.electrical:temperature", "Temperature", "Temperatur" },
            new[] { "autodesk.spec.aec.electrical:temperatureDifference", "Temperature Difference", "Temperaturdifferenz" },
            new[] { "autodesk.spec.aec.electrical:wattage", "Wattage", "Wattzahl" },
            new[] { "autodesk.spec.aec.electrical:wireDiameter", "Wire Diameter", "Kabeldurchmesser" },
            new[] { "autodesk.spec.aec.energy:energy", "Energy", "Energie" },
            new[] { "autodesk.spec.aec.energy:heatCapacityPerArea", "Heat Capacity per Area", "Wärmekapazität pro Fläche" },
            new[] { "autodesk.spec.aec.energy:heatTransferCoefficient", "Coefficient of Heat Transfer", "Wärmedurchgangskoeffizient" },
            new[] { "autodesk.spec.aec.energy:isothermalMoistureCapacity", "Isothermal Moisture Capacity", "Isothermische Feuchtigkeitskapazität" },
            new[] { "autodesk.spec.aec.energy:permeability", "Permeability", "Permeabilität" },
            new[] { "autodesk.spec.aec.energy:specificHeat", "Specific Heat", "Spezifische Wärmekapazität" },
            new[] { "autodesk.spec.aec.energy:specificHeatOfVaporization", "Specific Heat of Vaporization", "Spezifische Verdunstungswärme" },
            new[] { "autodesk.spec.aec.energy:thermalConductivity", "Thermal Conductivity", "Wärmeleitfähigkeit" },
            new[] { "autodesk.spec.aec.energy:thermalGradientCoefficientForMoistureCapacity", "Thermal Gradient Coefficient for Moisture Capacity", "Thermischer Gradientenkoeffizient für Feuchtigkeitskapazität" },
            new[] { "autodesk.spec.aec.energy:thermalMass", "Thermal Mass", "Thermisch wirksame Masse" },
            new[] { "autodesk.spec.aec.energy:thermalResistance", "Thermal Resistance", "Thermischer Widerstand" },
            new[] { "autodesk.spec.aec.hvac:airFlow", "Air Flow", "Luftstrom" },
            new[] { "autodesk.spec.aec.hvac:airFlowDensity", "Air Flow Density", "Luftstromdichte" },
            new[] { "autodesk.spec.aec.hvac:airFlowDividedByCoolingLoad", "Air Flow divided by Cooling Load", "Luftstrom geteilt durch Kühllast" },
            new[] { "autodesk.spec.aec.hvac:airFlowDividedByVolume", "Air Flow divided by Volume", "Luftstrom geteilt durch Volumen" },
            new[] { "autodesk.spec.aec.hvac:angularSpeed", "Angular Speed", "Winkelgeschwindigkeit" },
            new[] { "autodesk.spec.aec.hvac:areaDividedByCoolingLoad", "Area divided by Cooling Load", "Fläche geteilt durch Kühllast" },
            new[] { "autodesk.spec.aec.hvac:areaDividedByHeatingLoad", "Area divided by Heating Load", "Fläche geteilt durch Heizlast" },
            new[] { "autodesk.spec.aec.hvac:coolingLoad", "Cooling Load", "Kühllast" },
            new[] { "autodesk.spec.aec.hvac:coolingLoadDividedByArea", "Cooling Load divided by Area", "Kühllast geteilt durch Fläche" },
            new[] { "autodesk.spec.aec.hvac:coolingLoadDividedByVolume", "Cooling Load divided by Volume", "Kühllast geteilt durch Volumen" },
            new[] { "autodesk.spec.aec.hvac:crossSection", "Cross Section", "Querschnitt" },
            new[] { "autodesk.spec.aec.hvac:density", "Density", "Dichte" },
            new[] { "autodesk.spec.aec.hvac:diffusivity", "Diffusivity", "Diffusivität" },
            new[] { "autodesk.spec.aec.hvac:ductInsulationThickness", "Duct Insulation Thickness", "Stärke Luftkanaldämmung außen" },
            new[] { "autodesk.spec.aec.hvac:ductLiningThickness", "Duct Lining Thickness", "Stärke Luftkanaldämmung innen" },
            new[] { "autodesk.spec.aec.hvac:ductSize", "Duct Size", "Luftkanaldimension" },
            new[] { "autodesk.spec.aec.hvac:factor", "Factor", "Faktor" },
            new[] { "autodesk.spec.aec.hvac:flowPerPower", "Flow per Power", "Volumenstrom pro Leistung" },
            new[] { "autodesk.spec.aec.hvac:friction", "Friction", "Reibung" },
            new[] { "autodesk.spec.aec.hvac:heatGain", "Heat Gain", "Wärmegewinn" },
            new[] { "autodesk.spec.aec.hvac:heatingLoad", "Heating Load", "Heizlast" },
            new[] { "autodesk.spec.aec.hvac:heatingLoadDividedByArea", "Heating Load divided by Area", "Heizlast geteilt durch Fläche" },
            new[] { "autodesk.spec.aec.hvac:heatingLoadDividedByVolume", "Heating Load divided by Volume", "Heizlast geteilt durch Volumen" },
            new[] { "autodesk.spec.aec.hvac:massPerTime", "Mass per Time", "Massenstrom" },
            new[] { "autodesk.spec.aec.hvac:power", "Power", "Leistung" },
            new[] { "autodesk.spec.aec.hvac:powerDensity", "Power Density", "Leistungsdichte" },
            new[] { "autodesk.spec.aec.hvac:powerPerFlow", "Power per Flow", "Leistung pro Volumenstrom" },
            new[] { "autodesk.spec.aec.hvac:pressure", "Pressure", "Druck" },
            new[] { "autodesk.spec.aec.hvac:roughness", "Roughness", "Rauigkeit" },
            new[] { "autodesk.spec.aec.hvac:slope", "Slope", "Neigung" },
            new[] { "autodesk.spec.aec.hvac:temperature", "Temperature", "Temperatur" },
            new[] { "autodesk.spec.aec.hvac:temperatureDifference", "Temperature Difference", "Temperaturdifferenz" },
            new[] { "autodesk.spec.aec.hvac:velocity", "Velocity", "Geschwindigkeit" },
            new[] { "autodesk.spec.aec.hvac:viscosity", "Dynamic Viscosity", "Dynamische Viskosität" },
            new[] { "autodesk.spec.aec.infrastructure:stationing", "Stationing", "Stationen" },
            new[] { "autodesk.spec.aec.infrastructure:stationingInterval", "Stationing Interval", "Stationsintervall" },
            new[] { "autodesk.spec.aec.piping:density", "Density", "Dichte" },
            new[] { "autodesk.spec.aec.piping:flow", "Flow", "Volumenstrom" },
            new[] { "autodesk.spec.aec.piping:friction", "Friction", "Reibung" },
            new[] { "autodesk.spec.aec.piping:mass", "Mass", "Masse" },
            new[] { "autodesk.spec.aec.piping:massPerTime", "Mass per Time", "Massenstrom" },
            new[] { "autodesk.spec.aec.piping:pipeDimension", "Pipe Dimension", "Rohrbemaßung" },
            new[] { "autodesk.spec.aec.piping:pipeInsulationThickness", "Pipe Insulation Thickness", "Stärke Rohrdämmung außen" },
            new[] { "autodesk.spec.aec.piping:pipeMassPerUnitLength", "Mass per Unit Length", "Masse pro Längeneinheit" },
            new[] { "autodesk.spec.aec.piping:pipeSize", "Pipe Size", "Rohrdimension" },
            new[] { "autodesk.spec.aec.piping:pressure", "Pressure", "Druck" },
            new[] { "autodesk.spec.aec.piping:roughness", "Roughness", "Rauigkeit" },
            new[] { "autodesk.spec.aec.piping:slope", "Slope", "Neigung" },
            new[] { "autodesk.spec.aec.piping:temperature", "Temperature", "Temperatur" },
            new[] { "autodesk.spec.aec.piping:temperatureDifference", "Temperature Difference", "Temperaturdifferenz" },
            new[] { "autodesk.spec.aec.piping:velocity", "Velocity", "Geschwindigkeit" },
            new[] { "autodesk.spec.aec.piping:viscosity", "Dynamic Viscosity", "Dynamische Viskosität" },
            new[] { "autodesk.spec.aec.piping:volume", "Volume", "Volumen" },
            new[] { "autodesk.spec.aec.structural:acceleration", "Acceleration", "Beschleunigung" },
            new[] { "autodesk.spec.aec.structural:areaForce", "Area Force", "Flächenlast" },
            new[] { "autodesk.spec.aec.structural:areaForceScale", "Area Force Scale", "Flächenlastskala" },
            new[] { "autodesk.spec.aec.structural:areaSpringCoefficient", "Area Spring Coefficient", "Federkonstante Flächenbettung" },
            new[] { "autodesk.spec.aec.structural:barDiameter", "Bar Diameter", "Stabdurchmesser" },
            new[] { "autodesk.spec.aec.structural:crackWidth", "Crack Width", "Rissbreite" },
            new[] { "autodesk.spec.aec.structural:displacement", "Displacement/Deflection", "Verschiebung/Durchbiegung" },
            new[] { "autodesk.spec.aec.structural:energy", "Energy", "Energie" },
            new[] { "autodesk.spec.aec.structural:force", "Force", "Last" },
            new[] { "autodesk.spec.aec.structural:forceScale", "Force Scale", "Lastskala" },
            new[] { "autodesk.spec.aec.structural:frequency", "Frequency", "Frequenz" },
            new[] { "autodesk.spec.aec.structural:linearForce", "Linear Force", "Streckenlast" },
            new[] { "autodesk.spec.aec.structural:linearForceScale", "Linear Force Scale", "Streckenlastskala" },
            new[] { "autodesk.spec.aec.structural:linearMoment", "Linear Moment", "Lineares Moment" },
            new[] { "autodesk.spec.aec.structural:linearMomentScale", "Linear Moment Scale", "Lineare Momentskala" },
            new[] { "autodesk.spec.aec.structural:lineSpringCoefficient", "Line Spring Coefficient", "Federkonstante Lineare Bettung" },
            new[] { "autodesk.spec.aec.structural:mass", "Mass", "Masse" },
            new[] { "autodesk.spec.aec.structural:massPerUnitArea", "Mass per Unit Area", "Masse pro Flächeneinheit" },
            new[] { "autodesk.spec.aec.structural:massPerUnitLength", "Mass per Unit Length", "Masse pro Längeneinheit" },
            new[] { "autodesk.spec.aec.structural:moment", "Moment", "Moment" },
            new[] { "autodesk.spec.aec.structural:momentOfInertia", "Moment of Inertia", "Trägheitsmoment" },
            new[] { "autodesk.spec.aec.structural:momentScale", "Moment Scale", "Momentskala" },
            new[] { "autodesk.spec.aec.structural:period", "Period", "Periode" },
            new[] { "autodesk.spec.aec.structural:pointSpringCoefficient", "Point Spring Coefficient", "Federkonstante Senkfeder" },
            new[] { "autodesk.spec.aec.structural:pulsation", "Pulsation", "Pulsieren" },
            new[] { "autodesk.spec.aec.structural:reinforcementArea", "Reinforcement Area", "Bewehrungsfläche" },
            new[] { "autodesk.spec.aec.structural:reinforcementAreaPerUnitLength", "Reinforcement Area per Unit Length", "Bewehrungsfläche pro Längeneinheit" },
            new[] { "autodesk.spec.aec.structural:reinforcementCover", "Reinforcement Cover", "Bewehrungsüberdeckung" },
            new[] { "autodesk.spec.aec.structural:reinforcementLength", "Reinforcement Length", "Bewehrungslänge" },
            new[] { "autodesk.spec.aec.structural:reinforcementSpacing", "Reinforcement Spacing", "Bewehrungsabstände" },
            new[] { "autodesk.spec.aec.structural:reinforcementVolume", "Reinforcement Volume", "Bewehrungsvolumen" },
            new[] { "autodesk.spec.aec.structural:rotation", "Rotation", "Drehung" },
            new[] { "autodesk.spec.aec.structural:rotationalLineSpringCoefficient", "Rotational Line Spring Coefficient", "Federkonstante lineare Drehfeder" },
            new[] { "autodesk.spec.aec.structural:rotationalPointSpringCoefficient", "Rotational Point Spring Coefficient", "Federkonstante Drehfeder" },
            new[] { "autodesk.spec.aec.structural:sectionArea", "Section Area", "Schnittfläche" },
            new[] { "autodesk.spec.aec.structural:sectionDimension", "Section Dimension", "Schnittbemaßung" },
            new[] { "autodesk.spec.aec.structural:sectionModulus", "Section Modulus", "Widerstandsmoment" },
            new[] { "autodesk.spec.aec.structural:sectionProperty", "Section Property", "Schnitteigenschaft" },
            new[] { "autodesk.spec.aec.structural:stress", "Stress", "Spannung" },
            new[] { "autodesk.spec.aec.structural:surfaceAreaPerUnitLength", "Surface Area per Unit Length", "Fläche pro Längeneinheit" },
            new[] { "autodesk.spec.aec.structural:thermalExpansionCoefficient", "Thermal Expansion Coefficient", "Wärmedehnungskoeffizient" },
            new[] { "autodesk.spec.aec.structural:unitWeight", "Unit Weight", "Wichte" },
            new[] { "autodesk.spec.aec.structural:velocity", "Velocity", "Geschwindigkeit" },
            new[] { "autodesk.spec.aec.structural:warpingConstant", "Warping Constant", "Wölbwiderstand" },
            new[] { "autodesk.spec.aec.structural:weight", "Weight", "Gewicht" },
            new[] { "autodesk.spec.aec.structural:weightPerUnitLength", "Weight per Unit Length", "Gewicht pro Längeneinheit" },
            new[] { "autodesk.spec.discipline:architecture", "Architecture", "Architektur" },
            new[] { "autodesk.spec.discipline:electrical", "Electrical", "Elektro" },
            new[] { "autodesk.spec.discipline:energy", "Energy", "Energie" },
            new[] { "autodesk.spec.discipline:hvac", "HVAC", "HLK" },
            new[] { "autodesk.spec.discipline:infrastructure", "Infrastructure", "Infrastruktur" },
            new[] { "autodesk.spec.discipline:piping", "Piping", "Rohre" },
            new[] { "autodesk.spec.discipline:structural", "Structural", "Tragwerk" },
            new[] { "autodesk.spec.measurable:currency", "Currency", "Währung" },
            new[] { "autodesk.spec.reference:image", "Image", "Bild" },
            new[] { "autodesk.spec.string:url", "URL", "URL" },
        };

        private static readonly Dictionary<string, List<string>> ById = Index();

        /// <summary>The id Revit's name files give Common (Allgemein), the discipline every other one takes after.</summary>
        internal const string CommonDiscipline = "autodesk.spec:discipline";

        /// <summary>Revit's English and German names for the id, the English first; empty for an id the table hasn't.</summary>
        /// <param name="typeId">Revit's id, with or without its version: "autodesk.spec.aec:length-2.0.1".</param>
        internal static IReadOnlyList<string> Of(string typeId)
        {
            List<string> names;
            return ById.TryGetValue(Bare(typeId), out names) ? names.AsReadOnly() : new List<string>().AsReadOnly();
        }

        /// <summary>The id without its version, as "autodesk.spec.aec:length" for "autodesk.spec.aec:length-2.0.1".</summary>
        internal static string Bare(string typeId)
        {
            string id = (typeId ?? string.Empty).Trim();
            int dash = id.LastIndexOf('-');
            if (dash <= id.LastIndexOf(':')) return id;
            string version = id.Substring(dash + 1);
            return version.Length > 0 && version.All(c => char.IsDigit(c) || c == '.') ? id.Substring(0, dash) : id;
        }

        private static Dictionary<string, List<string>> Index()
        {
            var byId = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (string[] row in Table)
            {
                List<string> names;
                if (!byId.TryGetValue(row[0], out names)) byId[row[0]] = names = new List<string>();
                for (int i = 1; i < row.Length; i++)
                {
                    string name = row[i].Normalize(NormalizationForm.FormC);
                    if (!names.Contains(name, StringComparer.OrdinalIgnoreCase)) names.Add(name);
                }
            }
            return byId;
        }
    }
}