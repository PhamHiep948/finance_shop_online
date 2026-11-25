// Giao diện chung cho entity có khóa chính Id.
namespace Fin.Domain.Shared.Common
{
    /// <summary>Entity có khóa chính Id kiểu TKey.</summary>
    public interface IEntity<TKey>
    {
        TKey Id { get; set; }
    }
}
