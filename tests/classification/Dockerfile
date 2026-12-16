FROM python:3.11-slim

ENV HF_HOME=/model-cache \
    HF_HUB_DISABLE_TELEMETRY=1 \
    USE_TF=0 \
    PYTHONUNBUFFERED=1

RUN pip install --no-cache-dir --index-url https://download.pytorch.org/whl/cpu torch==2.8.0 \
    && pip install --no-cache-dir laya==0.5.3

WORKDIR /classification
COPY evaluar-laya.py correos-de-prueba.json correos-de-validacion.json ./
ENTRYPOINT ["python", "evaluar-laya.py"]
