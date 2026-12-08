using System.Net.Http.Headers;
using Oekolariet.Shared.Drafts;

namespace Oekolariet.CmsClient.Services;

// The clients envelope consists of: The draft from the body & ETag from the header.
// The page keeps both and seeds the ETag back as If-Match on PUT/Publish (so it can be used to check for concurrency issues).
public sealed record DraftWithETag(DraftDto Draft, EntityTagHeaderValue ETag);
