// Assets/Plugins/iOS/THSteps.mm

#import <CoreMotion/CoreMotion.h>
#include <atomic>
#include <stdint.h>

static CMPedometer *meter;
static std::atomic<int64_t> steps{0};
static std::atomic<uint64_t> generation{0};

extern "C" void TH_StopSteps() {
    ++generation;
    [meter stopPedometerUpdates];
    meter = nil;
    steps.store(0);
}

extern "C" bool TH_StartSteps() {
    TH_StopSteps();
    if (![CMPedometer isStepCountingAvailable]) return false;

    meter = [[CMPedometer alloc] init];
    uint64_t session = generation.load();
    [meter startPedometerUpdatesFromDate:[NSDate date]
        withHandler:^(CMPedometerData *data, NSError *error) {
            if (!error && data && generation.load() == session)
                steps.store(data.numberOfSteps.longLongValue);
        }];
    return true;
}

extern "C" int64_t TH_ReadSteps() {
    return steps.load();
}
