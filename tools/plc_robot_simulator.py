"""TCP/IP Server simulating an Industrial PLC / Pick-and-Place Robot receiving IVIS results."""

import socket
from datetime import datetime

HOST = "127.0.0.1"
PORT = 9000


def main():
    with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as srv:
        srv.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
        srv.bind((HOST, PORT))
        srv.listen(5)
        print(f"[PLC/ROBOT SIM] Listening on {HOST}:{PORT} ...")
        print("[PLC/ROBOT SIM] Waiting for IVIS HMI packets: RESULT,<OK|NG>,<X_mm>,<Y_mm>,<Angle_deg>")

        while True:
            conn, addr = srv.accept()
            with conn:
                data = conn.recv(1024).decode("ascii", errors="ignore").strip()
                if data:
                    ts = datetime.now().strftime("%H:%M:%S.%f")[:-3]
                    print(f"[{ts}] RX from IVIS -> {data}")


if __name__ == "__main__":
    main()
