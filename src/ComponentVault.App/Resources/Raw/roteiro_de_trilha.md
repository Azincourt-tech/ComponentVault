# Travessia da Serra Azul

Três dias, **42 km** e um só ponto de água no segundo dia. Este roteiro é um exemplo fictício, escrito para mostrar o que o leitor entende de *Markdown*.

![Serra ao entardecer, com as montanhas em camadas](cena_serra.jpg)

## Antes de sair

> [!WARNING]
> Com previsão de chuva forte, não vá. O trecho da crista não tem abrigo.

Confira a lista na véspera. Toque para marcar:

- [x] Avisar alguém do roteiro
- [x] Baixar o mapa para usar sem internet
- [ ] Separar 3 litros de água por pessoa
- [ ] Carregar a bateria reserva

### O que levar

1. Mochila de 40 a 50 litros
   - capa de chuva
   - saco estanque para o celular
2. Barraca para vento
3. Comida para **quatro** dias, um a mais que o plano
   - o fogareiro pede cartucho de 230 g
   - fogueira é ~~permitida~~ proibida no parque

## Os três dias

| Dia | Trecho | Distância | Subida |
|:----|:-------|----------:|-------:|
| 1 | Portaria até o Lajedo | 12 km | 640 m |
| 2 | Lajedo até o Vale Seco | 18 km | 910 m |
| 3 | Vale Seco até a Vila | 12 km | 220 m |

### Primeiro dia

A subida começa logo depois da portaria e só alivia na nascente. Encha as garrafas ali: a próxima água fica a 18 km[^agua].

> [!TIP]
> Saia antes das 7h. O sol pega a encosta inteira a partir das 10h.

### Segundo dia

É o dia mais longo. A crista tem vista dos dois lados e vento o tempo todo.

> A serra não tem pressa. Quem tem é a chuva.
>
> — placa na entrada do Lajedo

> [!IMPORTANT]
> Confirme a água do Vale Seco com a administração do parque antes de sair.

### Terceiro dia

Descida leve pela mata até a vila, com *sombra* quase o tempo todo.

## Quanto tempo leva

A conta usa 4 km por hora no plano, mais uma hora a cada 600 m de subida. A função `tempo_de_trilha` faz isso:

```python
def tempo_de_trilha(km, subida):
    """Horas de caminhada, sem contar as paradas."""
    return km / 4 + subida / 600

print(tempo_de_trilha(18, 910))  # 6.0
```

---

Mais sobre a sintaxe em [commonmark.org](https://commonmark.org).

[^agua]: Medida pela trilha principal. Na seca, a nascente do Lajedo pode não correr.
