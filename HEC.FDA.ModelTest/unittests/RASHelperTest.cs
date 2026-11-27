using HEC.FDA.Model.Spatial;
using Xunit;

namespace HEC.FDA.ModelTest.unittests;

public class RASHelperTest
{
    [Theory]
    [InlineData(float.MinValue)]
    [InlineData(float.MaxValue)]
    [InlineData(-9999f)]
    [InlineData(-99999f)]
    [InlineData(-32768f)]
    [InlineData(32767f)]
    [InlineData(65535f)]
    [InlineData(255f)]
    [InlineData(0f)]
    [InlineData(float.NaN)]
    public void OverwriteNoDataValuesShouldNormalizeDeclaredNoDataAndPreserveValidElevations(float noDataValue)
    {
        float[] elevations = [12.5f, noDataValue, -2.5f, noDataValue];

        RASHelper.OverwriteNoDataValues(ref elevations, noDataValue);

        Assert.Equal(new float[] { 12.5f, -9999f, -2.5f, -9999f }, elevations);
    }

    [Fact]
    public void OverwriteNoDataValuesShouldNormalizeInvalidSamplesAndPreserveUndeclaredValues()
    {
        float[] elevations = [float.MinValue, float.NaN, float.NegativeInfinity, float.PositiveInfinity,
            0f, -2.5f, 12.5f, 255f, 32767f, 65535f, float.MaxValue];

        RASHelper.OverwriteNoDataValues(ref elevations, -9999f);

        Assert.Equal(new float[] { -9999f, -9999f, -9999f, -9999f,
            0f, -2.5f, 12.5f, 255f, 32767f, 65535f, float.MaxValue }, elevations);
    }
}
