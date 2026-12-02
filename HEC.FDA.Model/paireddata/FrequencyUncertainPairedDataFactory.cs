using HEC.FDA.Model.utilities;
using Statistics;
using System;
using System.Linq;

namespace HEC.FDA.Model.paireddata
{
    /// <summary>
    /// Prepares frequency curves with increasing non-exceedance probabilities.
    /// Sampled curves use graphical-frequency monotonicity rules.
    /// </summary>
    public static class FrequencyUncertainPairedDataFactory
    {
        /// <summary>
        /// Calculates ordinate uncertainty from equivalent record length, including required points and tails.
        /// Input probabilities must be decreasing exceedance probabilities; flow values are unlogged.
        /// </summary>
        public static UncertainPairedData CreateFromLessSimple(
            double[] exceedanceProbabilities,
            double[] stageOrFlowValues,
            int equivalentRecordLength,
            CurveMetaData curveMetaData,
            bool usingStagesNotFlows)
        {
            ArgumentNullException.ThrowIfNull(curveMetaData);
            var (probabilities, distributions) = GraphicalFrequencyCalculators.LessSimpleMethod(
                exceedanceProbabilities, stageOrFlowValues, usingStagesNotFlows, equivalentRecordLength);

            // Complementing decreasing exceedance probabilities preserves the ordinate order.
            double[] nonExceedanceProbabilities = probabilities.Select(probability => 1 - probability).ToArray();
            return new UncertainPairedData(nonExceedanceProbabilities, distributions, curveMetaData,
                UncertainPairedDataSamplingMode.SplitTopAndBottomMonotonicity);
        }

        /// <summary>
        /// Retains supplied ordinate distributions and adds missing graphical tail endpoints.
        /// Input probabilities must be decreasing exceedance probabilities.
        /// Distributions describe stage or unlogged flow values and are retained by reference.
        /// </summary>
        public static UncertainPairedData CreateFromManualUncertainty(
            double[] exceedanceProbabilities,
            ContinuousDistribution[] distributions,
            CurveMetaData curveMetaData,
            bool usingStagesNotFlows)
        {
            ArgumentNullException.ThrowIfNull(curveMetaData);
            var (probabilities, extendedDistributions) = GraphicalFrequencyCalculators.ManualUncertainty(
                exceedanceProbabilities, distributions, usingStagesNotFlows);

            // Keep each distribution paired with its probability when changing probability convention.
            double[] nonExceedanceProbabilities = probabilities.Select(probability => 1 - probability).ToArray();
            return new UncertainPairedData(nonExceedanceProbabilities, extendedDistributions, curveMetaData,
                UncertainPairedDataSamplingMode.SplitTopAndBottomMonotonicity);
        }
    }
}
