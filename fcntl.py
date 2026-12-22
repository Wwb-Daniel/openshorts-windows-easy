"""Windows compatibility shim for POSIX fcntl.flock used by OpenShorts."""
import msvcrt
import os
import threading

LOCK_SH = 1
LOCK_EX = 2
LOCK_NB = 4
LOCK_UN = 8

_thread_lock = threading.Lock()


def _to_fd(fd):
    return fd.fileno() if hasattr(fd, "fileno") else int(fd)


def flock(fd, operation):
    fileno = _to_fd(fd)
    non_blocking = bool(operation & LOCK_NB)
    unlock = bool(operation & LOCK_UN)

    with _thread_lock:
        try:
            pos = os.lseek(fileno, 0, os.SEEK_CUR)
        except OSError:
            pos = None

        try:
            if pos is not None:
                os.lseek(fileno, 0, os.SEEK_SET)
            if unlock:
                try:
                    msvcrt.locking(fileno, msvcrt.LK_UNLCK, 1)
                except OSError:
                    pass
            else:
                mode = msvcrt.LK_NBLCK if non_blocking else msvcrt.LK_LOCK
                try:
                    msvcrt.locking(fileno, mode, 1)
                except OSError as exc:
                    if non_blocking:
                        raise BlockingIOError(str(exc)) from exc
                    raise
        finally:
            if pos is not None:
                try:
                    os.lseek(fileno, pos, os.SEEK_SET)
                except OSError:
                    pass
