using ClinicalTemplateReader.Models.Internals;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ProtocolPlanner.Models
{
    public class MetricModel
    {
        public string StructureId { get; set; }
        public string Metric { get; set; }
        public string Tolerance { get; set; }
        public string Value { get; set; }
        public string Evaluation { get; set; }
        public MetricModel(DoseMetricModel metric)
        {
            StructureId = metric.StructureId;
            switch (metric.MetricType)
            {
                case DoseMetricTypeEnum.MinDose:
                    Metric = "Dmin";
                    break;
                case DoseMetricTypeEnum.MaxDose:
                    Metric = "Dmax";
                    break;
                case DoseMetricTypeEnum.MeanDose:
                    Metric = "Dmean";
                    break;
                case DoseMetricTypeEnum.DoseAtVolume:
                    Metric = $"D{metric.InputValue} {(metric.InputUnit.ToString().Contains("Percent") ? "%" : metric.InputUnit.ToString())}";
                    break;
                case DoseMetricTypeEnum.VolumeAtDose:
                    Metric = $"V{metric.InputValue} {(metric.InputUnit.ToString().Contains("Percent") ? "%" : metric.InputUnit.ToString())}";
                    break; 
                default:
                    Metric = "Not currently implemented";
                    break;
            }
            Tolerance = $"{metric.TargetValue} {(metric.TargetUnit.ToString().Contains("Percent")?"%":metric.TargetUnit.ToString())}";
            Value = $"{metric.ResultValue:F2} {(metric.ResultUnit.ToString().Contains("Percent") ? "%" : metric.ResultUnit.ToString())}";
            Evaluation = metric.Pass.ToString();


        }
    }
}
