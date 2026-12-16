"""Compare the deployed classification prompt with a candidate on synthetic mail."""
import json
from pathlib import Path

import laya
import worker
from intent_rules import classify_by_intent


CASES = (
    ("seguimiento-inventario", "¿Ya quedó lo de la tarde?",
     ["Por favor envía hoy por la tarde el inventario mensual. Aún estamos esperando el archivo."],
     worker.REVIEW, "seguimiento"),
    ("aprobacion-renovacion", "¿Nos das luz verde para firmarlo?",
     ["El contrato de renovación ya fue revisado y podemos firmar en cuanto se autorice."],
     "aprobaciones", "aprobaciones"),
    ("seguimiento-reembolso", "¿Cuándo nos podrán dar una fecha?",
     ["El lunes acordaron avisarnos cuándo quedaría resuelto el reembolso pendiente."],
     worker.REVIEW, "seguimiento"),
    ("referencia-incompleta", "¿Qué pasó con eso?",
     ["Gracias por el aviso. Lo vemos luego."],
     worker.REVIEW, worker.REVIEW),
    ("entrega-confirmada", "Ya quedó lista la entrega, almacén firmó el acuse.",
     ["Quedamos en recibir el pedido antes de las cinco."],
     "confirmaciones", "confirmaciones"),
    ("respuesta-html", "<p>¿Ya quedó lo del jueves?</p><blockquote>¿Puedes aprobar el gasto?</blockquote>",
     ["Quedamos en enviar el informe de compras; todavía falta enviarlo."],
     worker.REVIEW, "seguimiento"),
    ("solicitud-nueva", "Por favor envíen una copia del último recibo a contabilidad.",
     ["Les comparto el directorio de contabilidad."],
     "solicitudes", "solicitudes"),
    ("entrega-completa", "Ya llegaron los uniformes y almacén firmó el acuse.",
     ["Ayer estaba pendiente que el proveedor entregara los uniformes."],
     "confirmaciones", "confirmaciones"),
)

CANDIDATE_INSTRUCTIONS = (
    "Clasifica la intención del párrafo Correo nuevo. Los mensajes anteriores aclaran "
    "el asunto. Identifica qué resultado pide el remitente: una fecha o avance de un compromiso "
    "es seguimiento; un permiso o visto bueno explícito es aprobación. Si el mensaje "
    "solo alude a un asunto que sigue sin identificar, envíalo a revisión."
)

CANDIDATE_CRITERIA = {
    "seguimiento": (
        "Seguimiento de un compromiso identificado. Pregunta si quedó listo, "
        "cómo va o cuándo estará listo algo que ya se pidió o se prometió."
    ),
    "aprobaciones": (
        "Pide una autorización o decisión explícita. La respuesta esperada es una "
        "aprobación, un rechazo o una elección, por ejemplo dar luz verde para firmar."
    ),
    worker.REVIEW: (
        "Referencia vaga sin tarea o asunto identificable aun después de leer "
        "los mensajes anteriores. Haría falta preguntar de qué se trata."
    ),
}


class CandidateModel:
    def __init__(self, model):
        self.model = model

    def predict(self, text, questions):
        question = questions["category"]
        question["instructions"] = CANDIDATE_INSTRUCTIONS
        question["criteria"].update(CANDIDATE_CRITERIA)
        return self.model.predict(text, questions)


def main():
    catalog = json.loads(Path("/catalogs/breldevs.json").read_text(encoding="utf-8-sig"))
    model = laya.load("convaiinnovations/laya-multilingual")
    candidate = CandidateModel(model)
    scores = {"actual": 0, "propuesta": 0, "reglas_y_laya": 0}
    total = 0

    for name, body, context, expected_alone, expected_with_context in CASES:
        for previous, expected in (([], expected_alone), (context, expected_with_context)):
            job = {"subject": "Consulta de operaciones", "body": body,
                   "previousMessages": previous, "catalog": catalog}
            results = {"actual": worker.classify(model, job),
                       "propuesta": worker.classify(candidate, job)}
            results["reglas_y_laya"] = classify_by_intent(job) or results["actual"]
            for version, result in results.items():
                scores[version] += int(result == expected)
            total += 1
            print(json.dumps({"caso": name, "contexto": bool(previous),
                              "esperado": expected, **results}, ensure_ascii=False))
    print(json.dumps({"aciertos": scores, "casos": total}, ensure_ascii=False))


if __name__ == "__main__":
    main()
