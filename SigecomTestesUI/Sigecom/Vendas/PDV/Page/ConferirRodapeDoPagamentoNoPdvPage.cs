using Autofac;
using NUnit.Framework;
using OpenQA.Selenium;
using SigecomTestesUI.Config;
using SigecomTestesUI.ControleDeInjecao;
using SigecomTestesUI.Login.Model;
using SigecomTestesUI.Sigecom.Vendas.Base.Interfaces;
using SigecomTestesUI.Sigecom.Vendas.PDV.Model;
using System;
using System.Collections.Generic;
using System.Globalization;
using DriverService = SigecomTestesUI.Services.DriverService;

namespace SigecomTestesUI.Sigecom.Vendas.PDV.Page
{
    public class ConferirRodapeDoPagamentoNoPdvPage : PageObjectModel
    {
        private static readonly CultureInfo CulturaBrasileira = new CultureInfo("pt-BR");
        private readonly Dictionary<string, string> _dadosDoPagamento;

        public ConferirRodapeDoPagamentoNoPdvPage(DriverService driver, Dictionary<string, string> dadosDoPagamento)
            : base(driver) => _dadosDoPagamento = dadosDoPagamento;

        public void RealizarFluxoDeConferirRodapeDoPagamento()
        {
            var valorParcial = ConverterParaDecimal(_dadosDoPagamento["ValorParcial"]);
            var valorComTroco = ConverterParaDecimal(_dadosDoPagamento["ValorComTroco"]);

            AbrirPdv();
            LancarProdutoPadrao();
            var totalDaVenda = ObterValorDoElemento(PdvModel.ElementoTotalParaPagar);
            Assert.That(totalDaVenda, Is.GreaterThan(valorParcial).And.LessThan(valorComTroco),
                "O total da venda precisa ficar entre o valor parcial e o valor com troco.");

            ClicarBotaoName(PdvModel.ElementoNamePagarPedido);
            VerificarSeOsTresQuadrosEstaoNaTela();

            SelecionarDinheiro();
            DigitarValorPago(_dadosDoPagamento["ValorParcial"]);
            VerificarQuadros("valor parcial digitado", valorParcial, totalDaVenda - valorParcial, 0);

            DigitarValorPago(_dadosDoPagamento["ValorComTroco"]);
            VerificarQuadros("valor com troco digitado", valorComTroco, 0, valorComTroco - totalDaVenda);

            LancarPagamento(_dadosDoPagamento["ValorParcial"]);
            VerificarQuadros("valor parcial lançado", valorParcial, totalDaVenda - valorParcial, 0);

            SelecionarDinheiro();
            DigitarValorPago(_dadosDoPagamento["ValorComTroco"]);
            VerificarQuadros("valor com troco digitado depois do parcial lançado", valorParcial + valorComTroco, 0,
                valorParcial + valorComTroco - totalDaVenda);

            SairDoPdvSemFinalizarAVenda();
        }

        private void AbrirPdv()
        {
            AcessarOpcaoMenu(PdvModel.BotaoMenuCadastro);
            AcessarOpcaoSubMenu(PdvModel.BotaoSubMenu);
        }

        private void LancarProdutoPadrao()
        {
            using var beginLifetimeScope = ControleDeInjecaoAutofac.Container.BeginLifetimeScope();
            var vendasBasePage = beginLifetimeScope.Resolve<Func<DriverService, IVendasBasePage>>()(DriverService);
            var idDoProduto = vendasBasePage.LancarProdutoPadraoNaVenda(PdvModel.ElementoTelaDePdv);
            Assert.IsNotEmpty(idDoProduto, "O produto padrão de venda não foi encontrado na pesquisa.");
        }

        private void VerificarSeOsTresQuadrosEstaoNaTela()
        {
            try
            {
                Assert.AreEqual("Faltando", DriverService.ObterValorElementoId(PdvModel.ElementoTituloDoFaltando));
                Assert.AreEqual("Troco", DriverService.ObterValorElementoId(PdvModel.ElementoTituloDoTroco));
            }
            catch (WebDriverException exception)
            {
                Assert.Fail("Os quadros Recebido, Faltando e Troco não apareceram. Confira se a configuração " +
                            $"\"Otimização da venda no PDV (piloto)\" está ligada. {exception.Message}");
            }
        }

        private void SelecionarDinheiro() =>
            DriverService.DigitarNoCampoId(PdvModel.GridDeFormaDePagamento, "1");

        private void DigitarValorPago(string valor) =>
            DriverService.SubstituirTextoDoCampoId(PdvModel.ElementoTotalPagamento, valor);

        private void LancarPagamento(string valor)
        {
            DigitarValorPago(valor);
            DriverService.RealizarAcaoDaTeclaDeAtalhoNaTelaId(PdvModel.ElementoTotalPagamento, Keys.Enter);
            EsperarAcaoEmSegundos(2);
        }

        private void VerificarQuadros(string momento, decimal recebido, decimal faltando, decimal troco) =>
            Assert.Multiple(() =>
            {
                Assert.AreEqual(recebido, ObterValorDoElemento(PdvModel.ElementoValorRecebido), $"Recebido: {momento}");
                Assert.AreEqual(faltando, ObterValorDoElemento(PdvModel.ElementoValorFaltando), $"Faltando: {momento}");
                Assert.AreEqual(troco, ObterValorDoElemento(PdvModel.ElementoValorDoTroco), $"Troco: {momento}");
            });

        private decimal ObterValorDoElemento(string idElemento) =>
            ConverterParaDecimal(DriverService.ObterValorElementoId(idElemento));

        private static decimal ConverterParaDecimal(string valor) =>
            decimal.Parse(valor.Replace("R$", string.Empty).Replace("\u00A0", string.Empty).Trim(),
                NumberStyles.Number, CulturaBrasileira);

        private void SairDoPdvSemFinalizarAVenda()
        {
            DriverService.FecharJanelaComEsc(PdvModel.ElementoTelaDePdv);
            DriverService.FecharJanelaComEsc(PdvModel.ElementoTelaDePdv);
            ResponderPergunta(Keys.Enter);
            DriverService.FecharJanelaComEsc(PdvModel.ElementoTelaDePdv);
            ResponderPergunta(Keys.Enter);
            ResponderPergunta(Keys.Escape);
            Assert.IsTrue(
                DriverService.VerificarSeAbriuJanelaComTituloIniciadoPor(LoginPageModel.InicioDoTituloDaTelaPrincipal),
                "O PDV não fechou.");
        }

        private void ResponderPergunta(string tecla)
        {
            DriverService.TrocarJanela();
            DriverService.RealizarAcaoDaTeclaDeAtalhoNaTelaId(PdvModel.ElementoTelaDePergunta, tecla);
            DriverService.TrocarJanela();
        }
    }
}
