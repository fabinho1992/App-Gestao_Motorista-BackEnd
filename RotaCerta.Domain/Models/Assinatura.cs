using RotaCerta.Domain.Common;
using RotaCerta.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RotaCerta.Domain.Models
{
    public class Assinatura : BaseEntity
    {
        public Guid MotoristaId { get; private set; }
        public StatusAssinatura Status { get; private set; }
        public DateTime TrialFimEm { get; private set; }
        public DateTime? ProximaCobrancaEm { get; private set; }
        public string? GatewayClienteId { get; private set; }
        public string? GatewayAssinaturaId { get; private set; }
        public bool LembreteEnviado { get; private set; }

        protected Assinatura() { }

        public Assinatura(Guid motoristaId, int diasTrial = 15)
        {
            MotoristaId = motoristaId;
            Status = StatusAssinatura.TrialAtivo;
            TrialFimEm = DateTime.UtcNow.AddDays(diasTrial);
        }

        public void VincularGateway(string clienteId, string assinaturaId)
            => (GatewayClienteId, GatewayAssinaturaId) = (clienteId, assinaturaId);

        public void ConfirmarPagamento(DateTime? vencimentoPago = null)
        {
            var hoje = DateTime.UtcNow.Date;

            DateTime proxima;
            if (vencimentoPago.HasValue)
            {
                // mantém o dia de vencimento do Asaas: vencimento pago + 1 mês
                proxima = DateTime.SpecifyKind(vencimentoPago.Value.Date, DateTimeKind.Utc).AddMonths(1);

                // se ficou meses sem pagar, avança até cair no futuro
                while (proxima <= hoje)
                    proxima = proxima.AddMonths(1);
            }
            else
            {
                // comportamento atual (fallback)
                proxima = hoje.AddMonths(1);
            }

            Status = StatusAssinatura.Ativa;
            ProximaCobrancaEm = proxima;
            LembreteEnviado = false;
        }
        public void MarcarInadimplente() => Status = StatusAssinatura.Inadimplente;
        public void Cancelar() => Status = StatusAssinatura.Cancelada;
        public void MarcarLembreteEnviado() => LembreteEnviado = true;

        public bool TemAcessoLiberado()
        {
            var hoje = DateTime.UtcNow.Date;

            return Status switch
            {
                StatusAssinatura.TrialAtivo => TrialFimEm.Date >= hoje,
                StatusAssinatura.Ativa => ProximaCobrancaEm.HasValue && ProximaCobrancaEm.Value.Date >= hoje,
                _ => false
            };
        }
    }
}
