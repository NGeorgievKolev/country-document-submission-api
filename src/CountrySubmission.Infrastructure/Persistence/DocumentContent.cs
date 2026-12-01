namespace CountrySubmission.Infrastructure.Persistence;

public sealed class DocumentContent
{
    public DocumentContent(Guid id, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Identifier must not be empty.", nameof(id));
        }

        Id = id;
        Data = data;
    }

    public Guid Id { get; private set; }
    public byte[] Data { get; private set; }
}
