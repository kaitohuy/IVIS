"""High-resolution stage timer for cycle time profiling."""

import time
from contextlib import contextmanager
from typing import Dict


class StageTimer:
    def __init__(self) -> None:
        self._start = time.perf_counter()
        self.stages: Dict[str, float] = {}

    @contextmanager
    def measure(self, name: str):
        t0 = time.perf_counter()
        try:
            yield
        finally:
            self.stages[name] = round((time.perf_counter() - t0) * 1000.0, 2)

    def total_ms(self) -> float:
        return round((time.perf_counter() - self._start) * 1000.0, 2)
