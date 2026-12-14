<script setup lang="ts">
import { screenshots } from '@/data/screenshots'
</script>

<template>
  <section id="screenshots" class="py-20 md:py-28">
    <div class="mx-auto max-w-6xl px-4 sm:px-6">
      <div class="mx-auto max-w-2xl text-center">
        <span class="text-sm font-semibold uppercase tracking-wider text-brand-500">Inside the app</span>
        <h2 class="mt-2 text-3xl font-bold tracking-tight sm:text-4xl">
          A clean, fast Android UI.
        </h2>
        <p class="mt-4 text-lg text-slate-600 dark:text-slate-300">
          Dashboard, friends, settings, and run history &mdash; everything you need to keep streaks alive.
        </p>
      </div>

      <div class="mt-14 grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
        <figure
          v-for="shot in screenshots"
          :key="shot.title"
          class="rounded-2xl border border-slate-200/70 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900"
        >
          <div class="mb-4 flex h-10 w-10 items-center justify-center rounded-xl bg-brand-500/10 text-xl text-brand-600">✓</div>
          <figcaption class="text-base font-semibold">{{ shot.title }}</figcaption>
          <p class="mt-2 text-sm leading-6 text-slate-600 dark:text-slate-300">{{ shot.description }}</p>
        </figure>
      </div>
    </div>
  </section>
</template>
