namespace HEC.FDA.Model.paireddata
{
    public enum UncertainPairedDataSamplingMode
    {
        /// <summary>
        /// Applies weak bottom-up monotonicity to every sampled curve.
        /// </summary>
        BottomUpMonotonicity,

        /// <summary>
        /// Applies strict bottom-up monotonicity below probability .5 and top-down otherwise.
        /// Deterministic curves use top-down correction.
        /// </summary>
        SplitTopAndBottomMonotonicity
    }
}
