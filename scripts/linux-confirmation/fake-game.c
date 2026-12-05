/* The fake game for the Linux confirmation job (plan 130): a Windows program that only waits. The job builds it with
   mingw-w64 and the flows run it under Wine as Quasimorph.exe, so QMM's game-running guard sees a real Wine process
   whose command line names the game. */
#include <windows.h>

int main(void)
{
    Sleep(INFINITE);
    return 0;
}
