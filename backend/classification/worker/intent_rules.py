"""Rules for clear intent before falling back to the statistical classifier."""
import re
import unicodedata
from html.parser import HTMLParser


class CurrentText(HTMLParser):
    def __init__(self):
        super().__init__()
        self.parts = []
        self.skipped = []
        self.finished = False

    def handle_starttag(self, tag, attrs):
        if (dict(attrs).get("id") or "").lower() in {"divrplyfwdmsg", "replyforwardmessage"}:
            self.finished = True
        if tag in {"blockquote", "script", "style"}:
            self.skipped.append(tag)
        if not self.finished and not self.skipped and tag in {"br", "div", "p"}:
            self.parts.append("\n")

    def handle_endtag(self, tag):
        if self.skipped and self.skipped[-1] == tag:
            self.skipped.pop()

    def handle_data(self, data):
        if not self.finished and not self.skipped:
            self.parts.append(data)


def normalize(body):
    parser = CurrentText()
    parser.feed(body[:18000])
    text = re.split(r"(?im)^\s*(?:de|from|enviado|sent):\s|^\s*>",
                    "".join(parser.parts), maxsplit=1)[0]
    text = unicodedata.normalize("NFKD", text.lower())
    return " ".join("".join(c for c in text if not unicodedata.combining(c)).split())


APPROVAL = re.compile(
    r"\b(?:das|dan|darias|darian|dar|da) (?:tu |su )?(?:luz verde|visto bueno)\b"
    r"|\b(?:autorizas|apruebas|autorizan|aprueban)\b"
    r"|\b(?:puedes|pueden|podrias|podrian) (?:nos |me )?(?:autorizar|aprobar)\b"
)
STATUS = re.compile(
    r"\b(?:ya quedo|como va|en que quedo|que paso con|cuando (?:estara|estaria|queda|"
    r"podran .*?(?:fecha|confirmar)|podremos .*?(?:fecha|confirmar)))\b"
)
COMMITMENT = re.compile(
    r"\b(?:acordamos|acordaron|quedamos en|se comprometieron|se comprometio|"
    r"nos prometieron|sigue pendiente|seguimos esperando|aun estamos esperando)\b[\s:]+[^.!?]{6,}"
)
VAGUE = re.compile(
    r"\b(?:lo de(?:l)? (?:lunes|martes|miercoles|jueves|viernes|sabado|domingo|ayer|hoy|"
    r"la (?:manana|tarde)|esta (?:manana|tarde))|con eso|con aquello|dar una fecha)\b"
)
DECISION = re.compile(r"\b(?:autoriza|aprueba|autorizar|aprobar|autorizacion|aprobacion|visto bueno|luz verde)\b")


def classify_by_intent(job):
    current = normalize(job["body"])
    if APPROVAL.search(current):
        return "aprobaciones"
    if "?" not in current or not STATUS.search(current) or DECISION.search(current):
        return None
    if COMMITMENT.search(current):
        return "seguimiento"
    if VAGUE.search(current):
        if any(COMMITMENT.search(normalize(part)) for part in job["previousMessages"]):
            return "seguimiento"
        return "requiere_revision"
    return None
