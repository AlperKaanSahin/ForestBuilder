using System.Collections.Generic;

public class RegionOffer
{
    public HexCoordinates Coordinates { get; }
    public IReadOnlyList<RegionData> Candidates { get; private set; }
    public int RerollIndex { get; private set; }

    public RegionOffer(
        HexCoordinates coordinates,
        List<RegionData> candidates,
        int rerollIndex = 0)
    {
        Coordinates = coordinates;
        Candidates = candidates;
        RerollIndex = rerollIndex;
    }

    public void UpdateCandidates(List<RegionData> candidates)
    {
        Candidates = candidates;
        RerollIndex++;
    }
}
