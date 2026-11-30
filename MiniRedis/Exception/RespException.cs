namespace MiniRedis.Resp;

public sealed class RespException(string mensagem) : Exception(mensagem);