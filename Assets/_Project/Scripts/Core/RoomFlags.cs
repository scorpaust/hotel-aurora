#nullable enable

namespace Aurora.Core
{
    public static class RoomFlags
    {
        public static string Visited(string roomId) => $"sala.{roomId}.visitada";
    }
}
