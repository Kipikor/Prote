public interface IResourceProvider
{
    // Метод, который пытается "добыть" ресурс.
    // Возвращает true, если ресурс был найден и отправлен.
    // Возвращает false, если ресурса нет или он не может быть отправлен.
    bool TryRequestResource(ResourceType resource);
}
