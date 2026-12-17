using System.ComponentModel.DataAnnotations;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MovieRental.Models;

public class Review
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }          // MongoDB generates it

    public int MovieId { get; set; }          // "link" to SQL Server, but no foreign key

    [Required, StringLength(100)]
    public string Author { get; set; } = string.Empty;

    [Range(1, 5)]
    public int Rating { get; set; }

    [BsonIgnoreIfNull]
    public string? Comment { get; set; }      // optional, so documents won't all have the same fields

    public List<string> Tags { get; set; } = new();

    [BsonIgnoreIfDefault]
    public bool IsSpoiler { get; set; }       // only stored when true

    [BsonIgnoreIfNull]
    public string? Language { get; set; }     // only stored when filled in

    public DateTime CreatedAt { get; set; }
}