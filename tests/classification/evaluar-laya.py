import json
from collections import defaultdict
from pathlib import Path

import laya


MODEL = "convaiinnovations/laya-multilingual"
CATALOGS = Path("/catalogs")
REVIEW = "requiere_revision"


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def classification_question(catalog):
    options = {
        entry["id"]: f'{entry["name"]}. {entry["description"]} Ejemplo: {entry["examples"][0]}'
        for entry in catalog["categories"]
    }
    options[REVIEW] = (
        "Mensaje ambiguo. Hace una referencia vaga a un asunto que el correo no identifica. "
        "Sin una acción o un asunto concreto es necesario pedir aclaración. Ejemplo: ¿Puedes revisar eso?"
    )
    return {
        "category": {
            "type": "choice",
            "instructions": (
                "Identifica la intención del mensaje completo y el estado de lo que describe. "
                "Prioriza lo que se pide o lo que está ocurriendo ahora. Una referencia vaga sin tema identificable requiere revisión."
            ),
            "criteria": options,
        }
    }


def main():
    fixture = read_json(Path("correos-de-prueba.json"))
    validation = read_json(Path("correos-de-validacion.json"))
    cases = fixture["cases"] + validation["cases"]
    catalogs = {
        catalog_id: classification_question(read_json(CATALOGS / f"{catalog_id}.json"))
        for catalog_id in {catalog for case in cases for catalog in case["catalogIds"]}
    }
    print(f"Cargando {MODEL}...")
    model = laya.load(MODEL)
    counts = defaultdict(lambda: defaultdict(lambda: {"aciertos": 0, "total": 0}))
    validation_ids = {case["id"] for case in validation["cases"]}
    for case in cases:
        group = "validacion" if case["id"] in validation_ids else "original"
        email = f'Asunto: {case["subject"]}\n\nMensaje: {case["body"]}'
        expected = REVIEW if case["expected"]["needsReview"] else case["expected"]["categoryId"]
        for catalog_id in case["catalogIds"]:
            questions = catalogs[catalog_id]
            answer = model.predict(email, questions)["answers"]["category"]
            choice = answer.get("choice")
            options = questions["category"]["criteria"]
            predicted = REVIEW if answer.get("abstain") or choice not in options else choice
            correct = expected == predicted
            counts[group][catalog_id]["total"] += 1
            counts[group][catalog_id]["aciertos"] += int(correct)
            print(json.dumps({
                "conjunto": group, "caso": case["id"], "catalogo": catalog_id, "esperado": expected,
                "resultado": predicted, "acierto": correct,
            }, ensure_ascii=False))
    print(json.dumps({"resumen": counts}, ensure_ascii=False))


if __name__ == "__main__":
    main()
