using ClinicalTemplateReader;
using ProtocolPlanner.Models;
using ProtocolPlanner.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using VMS.TPS.Common.Model.API;

[assembly: ESAPIScript(IsWriteable =true)]
namespace ProtocolPlanner.ViewModels
{
    public class MainViewModel:ViewModelBase
    {
		//private fields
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

        public ObservableCollection<DVHEstimationModelSummary> RapidPlanModels { get; private set; }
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
        private int _progressValue;

        public int ProgressValue
        {
            get { return _progressValue; }
            set { SetProperty(ref _progressValue,value); }
        }
        private int _optimizationProgressValue;

        public int OptimizationValue
        {
            get { return _optimizationProgressValue; }
            set { SetProperty(ref _optimizationProgressValue, value); }
        }
        private int _dvhEstimationValue;

        public int DVHEstimationValue
        {
            get { return _dvhEstimationValue; }
            set { SetProperty(ref _dvhEstimationValue,value); }
        }


        public ExternalPlanSetup AutoPlan { get; set; }
        public ObservableCollection<MetricModel> DoseMetrics { get; private set; }
        //constructor
        private ESAPIWorker _esapiWorker;
        private readonly object _rapidPlanModelsLockObject = new object();
        private readonly object _doseMetricsLockObject = new object();
        public MainViewModel(ESAPIWorker esapiWorker, ClinicalTemplate clinicalTemplate)
        {
            _esapiWorker = esapiWorker;
            _clinicalProtocols = clinicalTemplate;
			ClinicalProtocols = new List<Protocol>();
            RapidPlanModels = new ObservableCollection<DVHEstimationModelSummary>();
            BindingOperations.EnableCollectionSynchronization(RapidPlanModels, _rapidPlanModelsLockObject);
            DoseMetrics = new ObservableCollection<MetricModel>();
            BindingOperations.EnableCollectionSynchronization(DoseMetrics, _doseMetricsLockObject);
            GetClinicalProtocols();
            GetRapidPlanModels();
            GeneratePlanCommand = new RelayCommand(GeneratePlan, CanGeneratePlan);
            OptimizeCommand = new RelayCommand(OnOptimize, CanOptimize);
        }

        private void GetRapidPlanModels()
        {
            _esapiWorker.Run(scrptx =>
            {
                foreach (var model in scrptx.Calculation.GetDvhEstimationModelSummaries())
                {
                    RapidPlanModels.Add(model);
                }
            });
        }

        private void OnOptimize(object obj)
        {
            _esapiWorker.Run(scrptx =>
            {
                ESAPIOutputListener listener = null;
                try
                {
                    listener = new ESAPIOutputListener(message =>
                    {
                        if (message.StartsWith("Progress"))
                        {
                            DVHEstimationValue = Convert.ToInt16(message.Split(' ').Last().TrimEnd('%'));
                        }
                        else
                        {
                        if (message.StartsWith("Iteration"))
                            {
                                OptimizationValue += 25;
                            }
                            CalculationLog += "\n" + message;

                        }
                    });
                    Trace.Listeners.Add(listener);

                    CalculationLog = "Starting Optimization...";
                    ProgressValue = 10;//10
                    var dvhe_response = _clinicalProtocols.OptimizeFromRapidPlanModel(scrptx.Calculation.GetDvhEstimationModelStructures(SelectedRapidPlanModel.ModelUID),
                        AutoPlan,
                        SelectedRapidPlanModel,
                        null,
                        null,
                        false);//false for testing.
                    ProgressValue += 50;//60
                    CalculationLog += dvhe_response;
                    CalculationLog += "\nOptimization Complete.";
                    CalculationLog += "\nCalculating Dose";
                    AutoPlan.CalculateDose();
                    ProgressValue += 30;//90
                    CalculationLog += "\nDose Calculation Complete.";
                    CalculationLog += "\nComparing Dose Metrics to Clinical Protocol.";
                    var doseMetrics = _clinicalProtocols.CompareProtocolDoseMetrics(AutoPlan, SelectedClinicalProtocol);
                    foreach (var metric in doseMetrics)
                    {
                        DoseMetrics.Add(new MetricModel(metric));
                    }
                    ProgressValue += 10;//100
                }
                finally
                {
                    if (listener != null)
                    {
                        Trace.Listeners.Remove(listener);
                        listener.Dispose();
                    }
                }
            });
        }

        private bool CanOptimize(object arg)
        {
            return true;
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
            _esapiWorker.Run(scrptx =>
            {
                if (scrptx.Patient != null && scrptx.StructureSet != null)
                {
                    scrptx.Patient.BeginModifications();
                    var planTemplate = SelectedClinicalProtocol.Phases.First().PlanTemplate;
                    var autoPlan = _clinicalProtocols.GeneratePlanFromTemplate(null, //Course
                        scrptx.StructureSet, //Structure Set
                       planTemplate, //Plan Template
                        null, //target ID
                        null);//Machine Id
                    _clinicalProtocols.SetRx(planTemplate, autoPlan, "cGy");
                    MessageBox.Show("Plan Generated");
                    AutoPlan = autoPlan;
                }
            });
        }
        /// <summary>
        /// Check to determine if plan can be generated. 
        /// </summary>
        /// <param name="arg"></param>
        /// <returns></returns>
        private bool CanGeneratePlan(object arg)
        {
            return SelectedClinicalProtocol!=null;
        }
    }
}
