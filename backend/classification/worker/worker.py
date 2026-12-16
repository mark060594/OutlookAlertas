import argparse
import json
import os
import time
from urllib.error import HTTPError, URLError
from urllib.request import Request, urlopen

import laya
from intent_rules import classify_by_intent

REVIEW = "requiere_revision"


def post(path, body=None):
    request = Request(
        os.environ["LAYA_WORKER_URL"].rstrip("/") + path,
        data=json.dumps(body or {}).encode(),
        headers={
            "Authorization": "Bearer " + os.environ["LAYA_WORKER_TOKEN"],
            "Content-Type": "application/json",
        },
        method="POST",
    )
    try:
        with urlopen(request, timeout=45) as response:
            return response.status, json.load(response) if response.status == 200 else None
    except HTTPError as error:
        return error.code, None


def classify(model, job):
    options = {
        category["id"]: f'{category["name"]}. {category["description"]} '
        + " ".join(category["examples"][:1])
        for category in job["catalog"]["categories"]
    }
    options[REVIEW] = "Falta contexto para determinar el propósito o ninguna categoría aplica."
    text = f'Asunto: {job["subject"]}\nCorreo nuevo:\n{job["body"][:18000]}'
    if job["previousMessages"]:
        text += "\nMensajes anteriores:\n" + "\n---\n".join(job["previousMessages"])

    questions = {"category": {
        "type": "choice",
        "instructions": "Clasifica el propósito principal del correo nuevo. Usa los antecedentes solo para entenderlo.",
        "criteria": options,
    }}
    answer = model.predict(text, questions)["answers"]["category"]
    choice = answer.get("choice")
    return REVIEW if answer.get("abstain") or choice not in options else choice


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--job-id", type=int)
    parser.add_argument("--once", action="store_true")
    parser.add_argument("--simulated-only", action="store_true")
    parser.add_argument("--mailbox-type", choices=("individual", "shared"))
    parser.add_argument("--wait-for-result", type=int, metavar="SECONDS")
    parser.add_argument("--preview-job-id", type=int)
    args = parser.parse_args()
    model = laya.load("convaiinnovations/laya-multilingual")
    if args.preview_job_id is not None:
        status, job = post(f"/{args.preview_job_id}/preview")
        if status != 200:
            print(f"No se pudo evaluar el mensaje. HTTP {status}.")
            return 1
        intent = classify_by_intent(job) if job["catalog"].get("catalogId") == "breldevs" else None
        print(json.dumps({
            "jobId": job["jobId"], "original": job["priorCategory"],
            "nueva": intent or classify(model, job), "origin": "regla" if intent else "laya",
            "antecedentes": len(job["previousMessages"]),
        }, ensure_ascii=False))
        return 0

    parameters = []
    if args.job_id is not None:
        parameters.append(f"jobId={args.job_id}")
    if args.simulated_only:
        parameters.append("simulatedOnly=true")
    if args.mailbox_type:
        parameters.append(f"mailboxType={args.mailbox_type}")
    claim_path = "/claim" + ("?" + "&".join(parameters) if parameters else "")
    deadline = time.monotonic() + args.wait_for_result if args.wait_for_result else None
    while deadline is None or time.monotonic() < deadline:
        try:
            status, job = post(claim_path)
            if status == 200:
                intent = classify_by_intent(job) if job["catalog"].get("catalogId") == "breldevs" else None
                category = intent or classify(model, job)
                status, result = post(f'/{job["jobId"]}/result', {
                    "lease": job["lease"], "categoryId": category,
                })
                if status == 200:
                    origin = "regla" if intent else "laya"
                    print(json.dumps({"category": category, "origin": origin, **result}, ensure_ascii=False))
                    if args.once or args.job_id is not None or deadline is not None:
                        return 0
                else:
                    print(f"No se confirmó el resultado. HTTP {status}.")
            elif status != 204:
                print(f"No se obtuvo un trabajo. HTTP {status}.")
            if status == 401 or args.once:
                return 1
        except (OSError, URLError) as error:
            print(f"Conexión con el backend no disponible: {type(error).__name__}.")
            if args.once:
                return 1
        time.sleep(5)
    print("Terminó el tiempo de espera sin recibir un trabajo.")
    return 1


if __name__ == "__main__":
    raise SystemExit(main())
