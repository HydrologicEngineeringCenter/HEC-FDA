using Statistics;

namespace HEC.FDA.Model.paireddata
{
    /// <summary>
    /// A graphical frequency curve with a stage or flow designation.
    /// </summary>
    public sealed class GraphicalUncertainPairedData : UncertainPairedData
    {
        public bool UsingStagesNotFlows { get; }

        public GraphicalUncertainPairedData(bool usingStagesNotFlows = true)
            : base()
        {
            UsingStagesNotFlows = usingStagesNotFlows;
        }

        public GraphicalUncertainPairedData(double[] nonExceedanceProbabilities, IDistribution[] distributions,
            CurveMetaData curveMetaData, bool usingStagesNotFlows)
            : base(nonExceedanceProbabilities, distributions, curveMetaData,
                UncertainPairedDataSamplingMode.SplitTopAndBottomMonotonicity)
        {
            UsingStagesNotFlows = usingStagesNotFlows;
        }
    }
}
