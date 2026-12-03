namespace ProjetoFinal.Services
{
    // Erro devolvido pela API (ou falha para chegar até ela), com uma mensagem que pode ser mostrada na tela.
    public class ApiException : Exception
    {
        public int StatusCode { get; }

        public ApiException(int statusCode, string mensagem) : base(mensagem)
        {
            StatusCode = statusCode;
        }
    }
}
