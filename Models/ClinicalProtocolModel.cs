using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ProtocolPlanner.Models
{
    public class ClinicalProtocolModel
    {
        public string PlanName { get; set; }
        public double DosePerFraction { get; set; }
        public int NumberOfFractions { get; set; }
        public string Machine { get; set; }
        public string TargetID { get; set; }
    }
}
