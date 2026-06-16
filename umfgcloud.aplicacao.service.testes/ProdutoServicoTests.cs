using Microsoft.AspNetCore.Http;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using umfgcloud.loja.aplicacao.service.Classes;
using umfgcloud.loja.dominio.service.DTO;
using umfgcloud.loja.dominio.service.Entidades;
using umfgcloud.loja.dominio.service.Interfaces.Repositorios;

namespace umfgcloud.aplicacao.service.testes
{
    [TestClass]
    public class ProdutoServicoTests
    {
        private Mock<IProdutoRepositorio> _repositorioMock;
        private Mock<IHttpContextAccessor> _httpContextAccessorMock;
        private ProdutoServico _produtoServico;

        // Criamos essa classe "Fake" só para poder testar o método de Atualizar,
        // já que não podemos dar 'new' na classe abstrata diretamente.
        private class FakeProdutoUpdateDTO : ProdutoDTO.AbstractProdutoWithIdDTO { }

        [TestInitialize]
        public void Setup()
        {
            _repositorioMock = new Mock<IProdutoRepositorio>();
            _httpContextAccessorMock = new Mock<IHttpContextAccessor>();

            var context = new DefaultHttpContext();

            // TRUQUE: Vamos colocar o formato curto E o formato longo (URI) das Claims.
            // Assim, não importa como o GetUserSecurityToken() do AbstractServico busca esse dado, ele vai encontrar.
            var claims = new[]
            {
        new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
        new System.Security.Claims.Claim("nameid", Guid.NewGuid().ToString()),
        new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Email, "guilherme-937@teste.com"),
        new System.Security.Claims.Claim("email", "guilherme-937@teste.com")
    };

            var token = new System.IdentityModel.Tokens.Jwt.JwtSecurityToken(claims: claims);
            var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();

            // Removi o handler.OutboundClaimTypeMap.Clear() para evitar bagunçar o mapeamento padrão.
            // Como já colocamos as claims duplicadas ali em cima, não precisamos mais nos preocupar com isso.

            string tokenFalso = handler.WriteToken(token);

            // Colocamos o token de volta no cabeçalho para o AbstractServico ler na linha 45
            context.Request.Headers["Authorization"] = $"Bearer {tokenFalso}";

            _httpContextAccessorMock.Setup(_ => _.HttpContext).Returns(context);

            // Agora sim! O construtor vai conseguir extrair a string do Header e achar o e-mail lá dentro
            _produtoServico = new ProdutoServico(_httpContextAccessorMock.Object, _repositorioMock.Object);
        }

        [TestMethod]
        public async Task AdicionarAsync_DeveChamarRepositorioComSucesso()
        {
            var dto = new ProdutoDTO.ProdutoRequest
            {
                Descricao = "Produto Teste",
                EAN = "123456789",
                ValorCompra = 10.0m,
                ValorVenda = 20.0m
            };

            await _produtoServico.AdicionarAsync(dto);

            _repositorioMock.Verify(r => r.AdicionarAsync(It.IsAny<ProdutoEntity>()), Times.Once);
        }

        [TestMethod]
        public async Task AtualizarAsync_DeveChamarRepositorioComSucesso()
        {
            var id = Guid.NewGuid();

            // Usamos a classe Fake que criamos lá em cima no lugar da classe abstrata!
            var dto = new FakeProdutoUpdateDTO
            {
                Id = id,
                Descricao = "Produto Atualizado",
                EAN = "123456789",
                ValorCompra = 15.0m,
                ValorVenda = 30.0m
            };

            var produtoExistente = new ProdutoEntity(Guid.NewGuid().ToString(), "teste@teste.com");
            produtoExistente.SetDescricao("Produto Original");
            produtoExistente.SetEAN("000000000");
            produtoExistente.SetValorCompra(5.0m);
            produtoExistente.SetValorVenda(10.0m);

            _repositorioMock.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync(produtoExistente);

            await _produtoServico.AtualizarAsync(dto);

            _repositorioMock.Verify(r => r.ObterPorIdAsync(id), Times.Once);
            _repositorioMock.Verify(r => r.AtualizarAsync(It.IsAny<ProdutoEntity>()), Times.Once);
        }

        [TestMethod]
        public async Task ObterPorIdAsync_DeveRetornarProdutoMapeado()
        {
            var id = Guid.NewGuid();

            var produtoExistente = new ProdutoEntity(Guid.NewGuid().ToString(), "teste@teste.com");
            produtoExistente.SetDescricao("Produto Teste");
            produtoExistente.SetEAN("123456789");
            produtoExistente.SetValorCompra(10.0m);
            produtoExistente.SetValorVenda(20.0m);

            _repositorioMock.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync(produtoExistente);

            var resultado = await _produtoServico.ObterPorIdAsync(id);

            Assert.IsNotNull(resultado);
            Assert.AreEqual(produtoExistente.Descricao, resultado.Descricao);
            _repositorioMock.Verify(r => r.ObterPorIdAsync(id), Times.Once);
        }

        [TestMethod]
        public async Task ObterTodosAsync_DeveRetornarListaMapeada()
        {
            var produto = new ProdutoEntity(Guid.NewGuid().ToString(), "teste@teste.com");
            produto.SetDescricao("Produto Teste");
            produto.SetEAN("123456789");
            produto.SetValorCompra(10.0m);
            produto.SetValorVenda(20.0m);

            var listaProdutos = new List<ProdutoEntity> { produto };

            _repositorioMock.Setup(r => r.ObterTodosAsync()).ReturnsAsync(listaProdutos);

            var resultado = await _produtoServico.ObterTodosAsync();

            Assert.IsNotNull(resultado);
            _repositorioMock.Verify(r => r.ObterTodosAsync(), Times.Once);
        }

        [TestMethod]
        public async Task RemoverAsync_DeveChamarRepositorioComSucesso()
        {
            var id = Guid.NewGuid();

            var produtoExistente = new ProdutoEntity(Guid.NewGuid().ToString(), "teste@teste.com");

            _repositorioMock.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync(produtoExistente);

            await _produtoServico.RemoverAsync(id);

            _repositorioMock.Verify(r => r.ObterPorIdAsync(id), Times.Once);
            _repositorioMock.Verify(r => r.RemoverAsync(produtoExistente), Times.Once);
        }
    }
}