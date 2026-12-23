using Autofac;
using NUnit.Allure.Attributes;
using NUnit.Framework;
using SigecomTestesUI.ControleDeInjecao;
using SigecomTestesUI.Services;
using SigecomTestesUI.Sigecom.Vendas.PDV.Page;
using System;
using System.Collections.Generic;

namespace SigecomTestesUI.Sigecom.Vendas.PDV.Teste
{
    public class ConferirRodapeDoPagamentoNoPdvTeste : BaseTestes
    {
        [Test(Description = "Recebido, Faltando e Troco no rodapé do pagamento do PDV")]
        [AllureTag("CI")]
        [AllureSeverity(Allure.Commons.SeverityLevel.critical)]
        [AllureIssue("SIG-8428")]
        [AllureOwner("Takaki")]
        [AllureSuite("Conferir")]
        [AllureSubSuite("PDV")]
        public void ConferirRecebidoFaltandoETrocoNoPagamentoDoPdv()
        {
            var dadosDoPagamento = new Dictionary<string, string>
            {
                {"ValorParcial", "5"},
                {"ValorComTroco", "100"}
            };

            using var beginLifetimeScope = ControleDeInjecaoAutofac.Container.BeginLifetimeScope();
            var resolveConferirRodapeDoPagamentoNoPdvPage = beginLifetimeScope
                .Resolve<Func<DriverService, Dictionary<string, string>, ConferirRodapeDoPagamentoNoPdvPage>>();
            resolveConferirRodapeDoPagamentoNoPdvPage(DriverService, dadosDoPagamento)
                .RealizarFluxoDeConferirRodapeDoPagamento();
        }
    }
}
