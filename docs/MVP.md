# Escopo do MVP

Lista de presentes por categoria: o organizador monta a lista, compartilha um link e os convidados
contribuem com dinheiro ou avisam que compraram o presente.

## Regras

- **Meta da categoria:** média de (preço + frete) das opções. Congela na primeira contribuição ativa
  e é liberada se todas forem canceladas.
- **Categoria fecha** quando o dinheiro alcança a meta ou quando alguém compra uma opção (vai a 100%).
- Comprar uma categoria parcialmente financiada é permitido, com aviso ao comprador.
- Não é possível contribuir acima do valor que falta.
- **Barra do evento:** ponderada pelo valor das categorias.
- **A contribuição conta na barra assim que é declarada**; o organizador confirma ou cancela depois.
- **Pix direto ao organizador.** O app não processa pagamento. A chave só aparece para quem
  registra uma contribuição em dinheiro.

| Quem | O que vê |
| --- | --- |
| Visitante (sem conta) | Categorias, opções, percentual, valor que falta e o que já fechou |
| Organizador | Tudo, mais nomes, mensagens, valores e a opção comprada |

## Dentro

Cadastro, login e recuperação de senha; eventos com link público; categorias e opções com
preenchimento pela URL (com edição manual); contribuições; painel do organizador.

## Fora (depois)

Pagamento dentro do app, notificações, atualização automática de preços, múltiplos organizadores,
confirmação de e-mail e melhorias de UI.

## Pendências antes de publicar

- Configurar `ConnectionStrings:Default`, `Jwt:SecretKey` e `Email:*` (SMTP) por variáveis de ambiente.
- Aplicar as migrations no deploy (em desenvolvimento são aplicadas ao iniciar).
- Atrás de um proxy reverso, configurar *forwarded headers* para o limite de requisições usar o IP real.
- Os tokens ficam no `localStorage`; avaliar cookies `HttpOnly`.
