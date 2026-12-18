#include "fm_gate.h"
#include <chrono>
#include <cstdio>
int main() {
    if (!fm_selftest()) return 1;
    using clock=std::chrono::steady_clock;
    volatile int sum=0;
    constexpr int n=1000000;
    auto t=clock::now();
    for(int i=0;i<n;++i) sum+=fm_gate(1,1,i&1,1,0);
    if(sum!=0) return 2;
    double ns=std::chrono::duration<double,std::nano>(clock::now()-t).count()/n;
    std::printf("CDC ABI=%u, capabilities=%llu, gate: %d samples, mean %.1f ns (not desktop latency)\n",
        fm_cdc_interface(), (unsigned long long)fm_cdc_capabilities(), n,ns);
    return 0;
}
