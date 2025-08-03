using ClinicalTemplateReader;
using ProtocolPlanner.Models;
using ProtocolPlanner.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using VMS.TPS.Common.Model.API;

[assembly: ESAPIScript(IsWriteable =true)]
namespace ProtocolPlanner.ViewModels
{
    public class MainViewModel:ViewModelBase
    {
		//private fields
        private ScriptContext _context;
        private ClinicalTemplate _clinicalProtocols;
		//properties
        public List<Protocol> ClinicalProtocols { get; set; }
		private Protocol _selectedClinicalProtocol;

		public Protocol SelectedClinicalProtocol
        {
            get { return _selectedClinicalProtocol; }
            set
            {
                SetProperty(ref _selectedClinicalProtocol, value);
                GeneratePlanCommand.RaiseCanExecuteChanged();
                if (SelectedClinicalProtocol != null)
                {
                    ClinicalProtocolDetails = new ClinicalProtocolModel()
                    {
                        PlanName = SelectedClinicalProtocol.Phases.FirstOrDefault().ID,
                        DosePerFraction = SelectedClinicalProtocol.Phases.FirstOrDefault().PlanTemplate.DosePerFraction.Value,
                        NumberOfFractions = SelectedClinicalProtocol.Phases.FirstOrDefault().PlanTemplate.FractionCount.Value,
                        Machine = SelectedClinicalProtocol.Phases.FirstOrDefault().PlanTemplate.Fields.First().TreatmentUnit,
                        TargetID = SelectedClinicalProtocol.Phases.FirstOrDefault().PlanTemplate.PrescriptionSite.VolumeID
                    };
                }
            }
        }
		private ClinicalProtocolModel _clinicalProtocolDetails;


        public ClinicalProtocolModel ClinicalProtocolDetails
		{
			get { return _clinicalProtocolDetails; }
			set { SetProperty(ref _clinicalProtocolDetails, value); }
		}
		public RelayCommand GeneratePlanCommand { get; private set; }

        public List<DVHEstimationModelSummary> RapidPlanModels { get; private set; }
        private DVHEstimationModelSummary _selectedRapidPlanModel;

        public DVHEstimationModelSummary SelectedRapidPlanModel
        {
            get { return _selectedRapidPlanModel; }
            set {
                SetProperty(ref _selectedRapidPlanModel,value);
                OptimizeCommand.RaiseCanExecuteChanged();
            }
        }
        public RelayCommand OptimizeCommand { get; private set; }
        private string _calculationLog;

        public string CalculationLog
        {
            get { return _calculationLog; }
            set { SetProperty(ref _calculationLog,value); }
        }
        public ExternalPlanSetup AutoPlan { get; set; }
        public ObservableCollection<MetricModel> DoseMetrics { get; private set; }
        //constructor
        public MainViewModel(ScriptContext context, ClinicalTemplate clinicalTemplate)
        {
            _context = context;
            _clinicalProtocols = clinicalTemplate;
			ClinicalProtocols = new List<Protocol>();
            RapidPlanModels = new List<DVHEstimationModelSummary>();
            DoseMetrics = new ObservableCollection<MetricModel>();
            GetClinicalProtocols();
            GetRapidPlanModels();
            GeneratePlanCommand = new RelayCommand(GeneratePlan, CanGeneratePlan);
            OptimizeCommand = new RelayCommand(OnOptimize, CanOptimize);
        }

        private void GetRapidPlanModels()
        {
            foreach(var model in _context.Calculation.GetDvhEstimationModelSummaries())
            {
                RapidPlanModels.Add(model);
            }
        }

        private void OnOptimize(object obj)
        {
            CalculationLog = "Starting Optimization...";
            var dvhe_response =  _clinicalProtocols.OptimizeFromRapidPlanModel( _context.Calculation.GetDvhEstimationModelStructures(SelectedRapidPlanModel.ModelUID),
                AutoPlan,
                SelectedRapidPlanModel,
                null,
                null,
                false);//false for testing.
            CalculationLog += dvhe_response;
            CalculationLog += "\nOptimization Complete.";
            CalculationLog += "\nCalculating Dose";
            AutoPlan.CalculateDose();
            CalculationLog += "\nDose Calculation Complete.";
            CalculationLog += "\nComparing Dose Metrics to Clinical Protocol.";
            var doseMetrics = _clinicalProtocols.CompareProtocolDoseMetrics(AutoPlan, SelectedClinicalProtocol);
            foreach(var metric in doseMetrics)
            {
                DoseMetrics.Add(new MetricModel(metric));
            }
        }

        private bool CanOptimize(object arg)
        {
            return SelectedRapidPlanModel != null;
        }

        /// <summary>
        /// Read clinical protocols from server. 
        /// </summary>
        private void GetClinicalProtocols()
        {
            foreach(var protocol in _clinicalProtocols.ClinicalProtocols)
            {
                ClinicalProtocols.Add(protocol);
            }
        }
        /// <summary>
        /// Generate plan based on selected clinical protocol
        /// </summary>
        /// <param name="obj">NA</param>
        private void GeneratePlan(object obj)
        {
            if(_context.Patient!=null && _context.StructureSet != null)
            {
                _context.Patient.BeginModifications();
                var planTemplate = SelectedClinicalProtocol.Phases.First().PlanTemplate;
                var autoPlan = _clinicalProtocols.GeneratePlanFromTemplate(null, //Course
                    _context.StructureSet, //Structure Set
                   planTemplate, //Plan Template
                    null, //target ID
                    null);//Machine Id
                _clinicalProtocols.SetRx(planTemplate, autoPlan, "cGy");
                MessageBox.Show("Plan Generated");
                AutoPlan = autoPlan;
            }
        }
        /// <summary>
        /// Check to determine if plan can be generated. 
        /// </summary>
        /// <param name="arg"></param>
        /// <returns></returns>
        private bool CanGeneratePlan(object arg)
        {
            return SelectedClinicalProtocol != null;
        }
    }
}
