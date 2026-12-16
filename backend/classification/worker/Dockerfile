FROM python:3.11-slim
ENV HF_HOME=/model-cache HF_HUB_DISABLE_TELEMETRY=1 HF_HUB_OFFLINE=1 PYTHONUNBUFFERED=1 OMP_NUM_THREADS=4 MKL_NUM_THREADS=4
RUN pip install --no-cache-dir --index-url https://download.pytorch.org/whl/cpu torch==2.8.0 \
    && pip install --no-cache-dir laya==0.5.3
WORKDIR /worker
COPY worker.py intent_rules.py ./
ENTRYPOINT ["python", "worker.py"]