using AuroraRgb.Nodes;

namespace AuroraRgb.Profiles.ETS2.GSI.Nodes;

public class JobNode : Node {

    private readonly Box<ETS2MemoryStruct> _memdat;

    /// <summary>Reward in internal game-specific currency.</summary>
    public int income => _memdat.value.jobIncome;

    /// <summary>Localized name of the source city for display purposes.</summary>
    public string sourceCity = string.Empty;

    /// <summary>Localized name of the source company for display purposes.</summary>
    public string sourceCompany = string.Empty;

    /// <summary>Localized name of the destination city for display purposes.</summary>
    public string destinationCity = string.Empty;

    /// <summary>Localized name of the destination company for display purposes.</summary>
    public string destinationCompany = string.Empty;

    internal JobNode(string JSON) : base (JSON) { _memdat = new Box<ETS2MemoryStruct>(); }
    internal JobNode() : this(new Box<ETS2MemoryStruct>()) { }

    /// <summary>
    /// Creates an instance of JobNode and populates the fields with the given memory data structure.
    /// </summary>
    /// <param name="memdat">Data to populate fields with.</param>
    internal JobNode(Box<ETS2MemoryStruct> memdat) {
        _memdat = memdat;
    }
}