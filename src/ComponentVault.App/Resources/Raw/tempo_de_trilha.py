"""Quanto tempo leva uma trilha, pela distância e pela subida."""
from dataclasses import dataclass

RITMO = 4.0       # km por hora no plano
SUBIDA = 600.0    # metros de subida que somam uma hora


@dataclass
class Trecho:
    nome: str
    km: float
    subida: int = 0

    @property
    def horas(self) -> float:
        return self.km / RITMO + self.subida / SUBIDA


def formatar(horas: float) -> str:
    inteiras = int(horas)
    minutos = round((horas - inteiras) * 60)
    return f"{inteiras}h{minutos:02d}"


trechos = [
    Trecho("Portaria até o Lajedo", 12, 640),
    Trecho("Lajedo até o Vale Seco", 18, 910),
    Trecho("Vale Seco até a Vila", 12, 220),
]

for trecho in trechos:
    print(f"{trecho.nome}: {formatar(trecho.horas)}")

print("Total:", formatar(sum(t.horas for t in trechos)))
