"""Rigenera soltanto gli scaffali Unity, conservando l'arredo del ripiano basso."""
from pathlib import Path
from tempfile import TemporaryDirectory

import modelli_v4
from geo import REG, scrivi_obj


def main():
    assets = Path(__file__).resolve().parents[3] / "Assets/Resources/Models/v4"
    modelli_v4.negozio_interno()
    with TemporaryDirectory() as directory:
        temp = Path(directory)
        for name, shelf in REG.items():
            if not name.startswith("sc_"):
                continue
            # ShopStock popola gli altri livelli. Il ripiano a 15 cm resta decorativo.
            shelf.figli = [part for part in shelf.figli if part[2] < .6]
            scrivi_obj(name, temp)
            # Mantieni la libreria materiali originale, usata anche dalla scena cotta.
            obj = (temp / (name + ".obj")).read_text()
            materials = (assets / (name + ".mtl")).read_text().splitlines()
            for line in obj.splitlines():
                if line.startswith("usemtl ") and "newmtl " + line[7:] not in materials:
                    raise ValueError(f"{name} manca il materiale {line[7:]}")
            (assets / (name + ".obj")).write_text(obj)


if __name__ == "__main__":
    main()
