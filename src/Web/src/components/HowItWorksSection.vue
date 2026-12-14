<script setup lang="ts">
import { howItWorks } from '@/data/screenshots'
</script>

<template>
  <section id="how" class="border-y border-slate-200/70 bg-white py-20 dark:border-slate-800/70 dark:bg-slate-900/40 md:py-28">
    <div class="mx-auto max-w-6xl px-4 sm:px-6">
      <div class="mx-auto max-w-2xl text-center">
        <span class="text-sm font-semibold uppercase tracking-wider text-brand-500">How it works</span>
        <h2 class="mt-2 text-3xl font-bold tracking-tight sm:text-4xl">
          Four steps. Then you forget about it.
        </h2>
      </div>

      <ol class="mt-14 grid gap-8 sm:grid-cols-2 lg:grid-cols-4">
        <li
          v-for="step in howItWorks"
          :key="step.number"
          class="relative flex flex-col items-center text-center"
        >
          <div class="mb-5 flex h-14 w-14 items-center justify-center rounded-full bg-brand-500 text-lg font-bold text-white shadow-md shadow-brand-500/20">
            {{ step.number }}
          </div>
          <h3 class="text-lg font-semibold">{{ step.title }}</h3>
          <p class="mt-2 max-w-xs text-sm text-slate-600 dark:text-slate-300">
            {{ step.description }}
          </p>
        </li>
      </ol>
    </div>
  </section>
</template>
