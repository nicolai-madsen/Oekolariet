using Oekolariet.Shared.Drafts;

namespace Oekolariet.Application.Drafts;

// DTO = Data Transfer Object.
// This record looks exactly like a DTO, however, this one does not "transfer" anything, due to it not crossing the network.
// Nothing is serialized to JSON and sent to a client. It's all unpacked by the endpoint, and the Draft part goes to the Body
// and the RowVersion goes to the ETag Header.
public sealed record DraftWithVersion(
    DraftDto Draft,
    byte[] RowVersion);
