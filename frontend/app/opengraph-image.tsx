import { ImageResponse } from "next/og"

export const alt = "Ballast — requirement documents into technical artifacts"
export const size = { width: 1200, height: 630 }
export const contentType = "image/png"

export default function OpengraphImage() {
  return new ImageResponse(
    <div
      style={{
        width: "100%",
        height: "100%",
        display: "flex",
        flexDirection: "column",
        justifyContent: "space-between",
        padding: "80px",
        background: "#12121a",
        color: "#f5f5f7",
      }}
    >
      <div style={{ display: "flex", alignItems: "center", gap: "20px" }}>
        <div
          style={{
            width: "64px",
            height: "64px",
            borderRadius: "14px",
            background: "#4b47b8",
            display: "flex",
            alignItems: "center",
            justifyContent: "center",
            fontSize: "40px",
            fontWeight: 700,
            color: "#fff",
          }}
        >
          B
        </div>
        <div style={{ fontSize: "32px", fontWeight: 600 }}>Ballast</div>
      </div>
      <div style={{ display: "flex", flexDirection: "column", gap: "16px" }}>
        <div style={{ fontSize: "60px", fontWeight: 600, lineHeight: 1.1 }}>
          Requirements into technical artifacts
        </div>
        <div style={{ fontSize: "28px", color: "#a5a5b3" }}>
          Domain models, architecture, diagrams, and PoCs from a document.
        </div>
      </div>
    </div>,
    size
  )
}
